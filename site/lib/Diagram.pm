package Diagram;
# Mermaid diagrams as SVG, so that a page needs no script for them and follows the theme. GitHub shows the same text with Mermaid.
# Known: sequenceDiagram with participants and arrows, and flowchart LR or TD with [box], {question}, ([start]) and [(data)], arrows and |labels|.
use strict; use warnings; use utf8; use Exporter 'import'; use List::Util qw(max min sum0); use Highlight qw(esc);
our @EXPORT_OK = qw(diagram);
my $number = 0;

sub diagram {
    my ($text, $label) = @_; $number++;
    return $text =~ /^\s*sequenceDiagram/ ? sequence($text, $label) : $text =~ /^\s*flowchart\s+(LR|TD)/ ? flow($text, $1, $label) : die "unknown diagram: " . substr($text, 0, 40) . "\n";
}
sub frame { my ($w, $h, $body, $label, $kind, $x0) = @_; $w += $x0 //= 0; $_ = int($_ + .5) for $w, $h, $x0; qq(<div class="diagram" dir="ltr" tabindex="0" role="group" aria-label=") . esc($label) . qq("><svg class="$kind" viewBox="-$x0 0 $w $h" width="$w" height="$h" role="img" aria-label=") . esc($label) . qq("><defs><marker id="arrow$number" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0 0 10 5 0 10z"/></marker></defs>$body</svg></div>\n) }
sub width { my $t = shift; my $n = 0; for (split //, $t) { $n += /[ilj.,:;'|! ]/ ? 4.2 : /[mwMW]/ ? 11 : /[A-Z]/ ? 9.2 : /[\x{600}-\x{6ff}]/ ? 7 : 7.6 } $n }
sub lines { my ($x, $y, $class, @l) = @_; my $top = $y - (@l - 1) * 9 + 5; join '', map { sprintf '<text class="%s" x="%.0f" y="%.0f"%s>%s</text>', $class, $x, $top + 18 * $_, ($l[$_] =~ /[\x{600}-\x{6ff}]/ ? ' direction="rtl"' : ''), esc($l[$_]) } 0 .. $#l }

sub sequence {
    my ($text, $label) = @_; my (@who, %x, %name, $s); my $y = 62; my @l = split /\n/, $text; my $gap = 230;
    for (@l) { if (/participant (\w+)(?: as (.+))?/) { push @who, $1; $name{$1} = $2 // $1 } }
    $gap = max(170, min(270, 900 / @who)); $x{$who[$_]} = 80 + $gap * $_ for 0 .. $#who;
    for (@l) {
        if (/^\s*Note over (\w+)(?:,\s*(\w+))?: (.+)/) { my ($a, $b, $t) = ($x{$1}, $x{$2 // $1}, $3); $y += 46; my $w = max(abs($b - $a) + 60, width($t) + 24); my $mid = ($a + $b) / 2; $s .= sprintf '<g class="remark"><rect x="%.0f" y="%.0f" width="%.0f" height="28" rx="6"/>%s</g>', $mid - $w / 2, $y - 20, $w, lines($mid, $y - 6, 'say', $t); next }
        next unless /^\s*(\w+)\s*(--?>>)\s*(\w+): (.+)/; my ($a, $d, $b, $t) = ($x{$1}, $2, $x{$3}, $4); my $dir = $b <=> $a; $y += 42;
        my $kind = $t =~ /\b(401|403|422|5\d\d)\b/ ? 'bad' : $t =~ /refresh|new token|جديد|تجديد/i ? 'new' : 'ok';
        my $dash = $d eq '-->>' ? ' stroke-dasharray="5 4"' : '';
        if (!$dir) { $s .= sprintf '<g class="%s"><path fill="none" d="M%d %d h34 v18 h-28"%s marker-end="url(#arrow%d)"/><text class="say left" x="%d" y="%d">%s</text></g>', $kind, $a, $y - 12, $dash, $number, $a + 42, $y + 1, esc($t); next }
        $s .= sprintf '<g class="%s"><line x1="%d" y1="%d" x2="%d" y2="%d"%s marker-end="url(#arrow%d)"/>%s</g>', $kind, $a, $y, $b - 2 * $dir, $y, $dash, $number, lines(($a + $b) / 2, $y - 13, 'say', $t);
    }
    my $h = $y + 26; my $lanes = join '', map { my $w = max(110, width($name{$_}) + 26); sprintf '<line class="lane" x1="%d" y1="46" x2="%d" y2="%d"/><rect class="box" x="%d" y="10" width="%d" height="36" rx="8"/>%s', $x{$_}, $x{$_}, $h, $x{$_} - $w / 2, $w, lines($x{$_}, 28, 'who', $name{$_}) } @who;
    return frame(160 + $gap * $#who, $h, $lanes . $s, $label, 'sequence');
}

sub flow {
    my ($text, $way, $label) = @_; my (%node, @order, @edges);
    my $see = sub { my $t = shift; my ($id, $rest) = $t =~ /^\s*(\w+)\s*(.*?)\s*$/ or die "node? $t\n"; if (!$node{$id}) { $node{$id} = { id => $id, text => $id, shape => 'box' }; push @order, $id } if ($rest =~ /^(\(\[|\[\(|\[|\{|\()"?(.*?)"?(\]\)|\)\]|\]|\}|\))$/) { $node{$id}{text} = $2; $node{$id}{shape} = { '([' => 'round', '[(' => 'data', '{' => 'ask', '(' => 'round' }->{$1} // 'box' } $id };
    for my $l (split /\n/, $text) {
        next if $l =~ /^\s*(flowchart|%%|$)/; my @part = split /\s*(-\.->|-->|---)\s*(?:\|([^|]*)\|)?\s*/, $l; my $from = $see->(shift @part);
        while (@part) { my ($arrow, $say, $to) = splice @part, 0, 3; $to = $see->($to); push @edges, { from => $from, to => $to, say => $say // '', dash => $arrow eq '-.->' }; $from = $to }
    }
    # An arrow back to an earlier box does not count for the order.
    my (%seen, %open, %next); push @{ $next{ $_->{from} } }, $_ for @edges;
    my $walk; $walk = sub { my $n = shift; $seen{$n} = $open{$n} = 1; for my $e (@{ $next{$n} || [] }) { if ($open{ $e->{to} }) { $e->{back} = 1 } elsif (!$seen{ $e->{to} }) { $walk->($e->{to}) } } $open{$n} = 0 }; $seen{$_} || $walk->($_) for @order;
    my %rank = map { $_ => 0 } @order; for (1 .. @order) { for my $e (grep { !$_->{back} } @edges) { $rank{ $e->{to} } = max($rank{ $e->{to} }, $rank{ $e->{from} } + 1) } }
    my @rows; push @{ $rows[ $rank{$_} ] }, $_ for @order;
    for my $n (values %node) { my @t = split /<br\s*\/?>/, $n->{text}; $n->{lines} = \@t; $n->{w} = max(84, max(map { width($_) } @t) + ($n->{shape} eq 'ask' ? 54 : 30)); $n->{h} = 24 + 18 * @t + ($n->{shape} eq 'ask' ? 14 : 0) }
    my $across = $way eq 'LR'; my $said = max(0, map { width($_->{say}) } @edges); my $between = $across ? max(38, $said + 30) : ($said ? 58 : 42);
    # A long row would be too small to read on the page, so it goes down in place of across.
    if ($across && sum0(map { max(map { $node{$_}{w} } @$_) + $between } @rows) > 840) { $across = 0; $between = $said ? 58 : 36 }
    # An arrow over several rows gets a place of its own in each of them, so that it does not run through other boxes.
    my (@links, $extra); for my $e (grep { !$_->{back} } @edges) { my @way = ($e->{from}); for my $r ($rank{ $e->{from} } + 1 .. $rank{ $e->{to} } - 1) { my $id = '+' . ++$extra; $node{$id} = { id => $id, w => 16, h => 16 }; push @{ $rows[$r] }, $id; push @way, $id } push @way, $e->{to}; $e->{way} = \@way; push @links, [$way[$_], $way[$_ + 1]] for 0 .. $#way - 1 }
    for my $round (1 .. 8) {
        my $down = $round % 2; for my $r ($down ? (1 .. $#rows) : reverse(0 .. $#rows - 1)) {
            my $other = $rows[$down ? $r - 1 : $r + 1]; my %at = map { $other->[$_] => $_ - $#$other / 2 } 0 .. $#$other; my %now = map { $rows[$r][$_] => $_ - $#{ $rows[$r] } / 2 } 0 .. $#{ $rows[$r] };
            my %want = map { my $n = $_; my @p = map { $down ? ($_->[1] eq $n ? $at{ $_->[0] } : ()) : ($_->[0] eq $n ? $at{ $_->[1] } : ()) } @links; $n => @p ? sum0(@p) / @p : $now{$n} } @{ $rows[$r] };
            @{ $rows[$r] } = sort { $want{$a} <=> $want{$b} || $now{$a} <=> $now{$b} } @{ $rows[$r] };
        }
    }
    my ($pos, @size) = (14); for my $r (@rows) { push @size, sum0(map { $across ? $node{$_}{h} : $node{$_}{w} } @$r) + 26 * $#$r } my $wide = max(@size);
    for my $i (0 .. $#rows) { my $thick = max(map { $across ? $node{$_}{w} : $node{$_}{h} } @{ $rows[$i] }); my $at = 14 + ($wide - $size[$i]) / 2; for (@{ $rows[$i] }) { my $n = $node{$_}; my $mine = $across ? $n->{h} : $n->{w}; @$n{ $across ? qw(y x) : qw(x y) } = ($at + $mine / 2, $pos + $thick / 2); $at += $mine + 26 } $pos += $thick + $between } $pos -= $between;
    my ($w, $h) = $across ? ($pos + 14, $wide + 28) : ($wide + 28, $pos + 14); my ($out, $over) = ('', ''); my $side = 0; my $left = 0;
    for my $e (@edges) {
        my ($a, $b) = @node{ @$e{qw(from to)} }; my ($d, $lx, $ly);
        if ($e->{back}) { $side += 26; if ($across) { my $low = $h - 14 + $side; $d = sprintf 'M%.0f %.0f V%.0f H%.0f V%.0f', $a->{x}, $a->{y} + $a->{h} / 2, $low, $b->{x}, $b->{y} + $b->{h} / 2 + 2; ($lx, $ly) = (($a->{x} + $b->{x}) / 2, $low - 8) } else { my $to = $a->{x} < $wide / 2 + 13 ? -1 : 1; if ($to < 0) { $side -= 26; $left += 26 } my $far = $to < 0 ? 14 - $left : $w - 14 + $side; $d = sprintf 'M%.0f %.0f H%.0f V%.0f H%.0f', $a->{x} + $to * $a->{w} / 2, $a->{y}, $far, $b->{y}, $b->{x} + $to * ($b->{w} / 2 + 2); ($lx, $ly) = ($far, ($a->{y} + $b->{y}) / 2) } }
        else {
            my @p = map { $node{$_} } @{ $e->{way} }; my ($x, $y) = $across ? ($a->{x} + $a->{w} / 2, $a->{y}) : ($a->{x}, $a->{y} + $a->{h} / 2); $d = sprintf 'M%.0f %.0f', $x, $y;
            for my $k (1 .. $#p) { my $q = $p[$k]; my $last = $k == $#p; my ($u, $v) = $across ? ($last ? $q->{x} - $q->{w} / 2 - 1 : $q->{x}, $q->{y}) : ($q->{x}, $last ? $q->{y} - $q->{h} / 2 - 1 : $q->{y});
                if ($across) { my $m = ($x + $u) / 2; $d .= sprintf ' C%.0f %.0f %.0f %.0f %.0f %.0f', $m, $y, $m, $v, $u, $v; ($lx, $ly) = ($m, ($y + $v) / 2 - 9) if $k == 1 } else { my $m = ($y + $v) / 2; $d .= sprintf ' C%.0f %.0f %.0f %.0f %.0f %.0f', $x, $m, $u, $m, $u, $v; ($lx, $ly) = (($x + $u) / 2 + (@p > 2 ? ($u <=> $x) * 12 : 0), $m + (@p > 2 ? 9 : 0)) if $k == 1 }
                ($x, $y) = ($u, $v) }
        }
        $out .= sprintf '<path class="edge" d="%s"%s marker-end="url(#arrow%d)"/>', $d, $e->{dash} ? ' stroke-dasharray="5 4"' : '', $number;
        if (length $e->{say}) { my $t = width($e->{say}) + 10; $over .= sprintf '<rect class="under" x="%.0f" y="%.0f" width="%.0f" height="18" rx="4"/>%s', $lx - $t / 2, $ly - 9, $t, lines($lx, $ly, 'say', $e->{say}) }
    }
    $out .= $over;
    if ($side) { $across ? ($h += $side) : ($w += $side + 10 + $said / 2) } my $x0 = $left ? $left + 10 + $said / 2 : 0;
    for (@order) { my $n = $node{$_}; my ($x, $y, $nw, $nh) = @$n{qw(x y w h)}; my ($l, $t) = ($x - $nw / 2, $y - $nh / 2);
        $out .= $n->{shape} eq 'ask' ? sprintf('<path class="ask" d="M%.0f %.0f L%.0f %.0f H%.0f L%.0f %.0f L%.0f %.0f H%.0f z"/>', $l, $y, $l + 16, $t, $l + $nw - 16, $l + $nw, $y, $l + $nw - 16, $t + $nh, $l + 16)
            : $n->{shape} eq 'data' ? sprintf('<path class="data" d="M%.0f %.0f v%.0f a%.0f 6 0 0 0 %.0f 0 v-%.0f a%.0f 6 0 0 0 -%.0f 0 a%.0f 6 0 0 0 %.0f 0"/>', $l, $t + 5, $nh - 10, $nw / 2, $nw, $nh - 10, $nw / 2, $nw, $nw / 2, $nw)
            : sprintf('<rect class="%s" x="%.0f" y="%.0f" width="%.0f" height="%.0f" rx="%d"/>', $n->{shape}, $l, $t, $nw, $nh, $n->{shape} eq 'round' ? $nh / 2 : 8);
        $out .= lines($x, $y, 'who', @{ $n->{lines} });
    }
    return frame($w, $h, $out, $label, 'flow', $x0);
}
1;
