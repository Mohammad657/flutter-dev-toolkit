package Markdown;
# The parts of GitHub Markdown that the guides use. Anything unknown is shown as text, so look at the page after writing something new.
use strict; use warnings; use utf8; use Exporter 'import'; use Highlight qw(highlight esc); use Diagram qw(diagram);
our @EXPORT_OK = qw(markdown slug plain);

# Given by the builder: link (address), figure (name, text), demo (name). toc and words are filled here.
our (%on, @toc, $last);

# Places where a long name in a table may break on a phone: SignIn|Path, auth/|login.
sub soft { my ($t) = @_; $t =~ s{(<code[^>]*>)([^<]*)(</code>)}{my ($a, $b, $c) = ($1, $2, $3); $b =~ s{(?<=[a-z])(?=[A-Z])|(?<=[/_])(?=[A-Za-z])}{<wbr>}g; $a . $b . $c}ge; return $t }
sub slug { my $id = lc shift; $id =~ s/<[^>]+>//g; $id =~ s/`//g; $id =~ s/[^\w\s-]//g; $id =~ s/^\s+|\s+$//g; $id =~ s/\s/-/g; $id }
sub plain { my $t = shift; $t =~ s/<[^>]+>//g; $t =~ s/&lt;/</g; $t =~ s/&gt;/>/g; $t =~ s/&quot;/"/g; $t =~ s/&amp;/&/g; $t }

sub inline {
    my $t = shift; my @keep; my $save = sub { push @keep, shift; "\x01$#keep\x02" };
    $t =~ s/`([^`]+)`/$save->('<code dir="ltr">' . esc($1) . '<\/code>')/ge;
    $t =~ s{<(kbd)>([^<]*)</kbd>}{$save->("<kbd>" . esc($2) . "</kbd>")}ge;
    $t =~ s{<(https?://[^>\s]+)>}{$save->('<a href="' . esc($1) . '" dir="ltr">' . esc($1) . '</a>')}ge;
    $t = esc($t); $t =~ s/&lt;br&gt;/<br>/g;
    $t =~ s/\[([^\]]+)\]\(([^)\s]+)\)/my ($say, $to) = ($1, $on{link}->($2)); $save->("<a href=\"$to\">") . $say . '<\/a>'/ge;
    $t =~ s/\*\*(.+?)\*\*/<strong>$1<\/strong>/g; $t =~ s/(?<![\w*])\*([^*\s][^*]*)\*(?!\w)/<em>$1<\/em>/g;
    1 while $t =~ s/\x01(\d+)\x02/$keep[$1]/g; return $t;
}

sub code { my ($kind, $title, $code) = @_; my $name = $title // { powershell => 'PowerShell', bash => 'Shell', sh => 'Shell', json => 'JSON', yaml => 'YAML', dart => 'Dart', diff => 'Diff', http => 'HTTP', kotlin => 'Kotlin', text => '' }->{ $kind || 'text' } // '';
    return qq(<div class="code" dir="ltr" data-kind=") . ($kind || 'text') . qq(">) . (length $name ? '<p class="file">' . esc($name) . '</p>' : '') . qq(<pre tabindex="0"><code>) . highlight($kind, $code) . "</code></pre></div>\n" }

# The cell with the link is the title. A cell before it is the text, and so is the first one after it. Code and single words go to the end.
sub cards {
    my $o = '<ul class="cards">';
    for (@_) {
        my @c = split /\s*\|\s*/, s{^\|\s*|\s*\|\s*$}{}gr; my ($at) = grep { $c[$_] =~ /^\[/ } 0 .. $#c; my ($name, $to) = $c[$at] =~ /^\[(.+)\]\((.+)\)$/ or die "a card without a link: $_\n"; my @rest = map { $c[$_] } grep { $_ != $at } 0 .. $#c;
        $o .= '<li><a href="' . $on{link}->($to) . '">' . $on{picture}->($to) . '<strong>' . esc($name) . '</strong><span>' . inline($rest[0]) . '</span>' . ($#rest ? '<small>' . inline($rest[1]) . '</small>' : '') . '</a></li>';
    }
    return "$o</ul>\n";
}

sub markdown {
    my @l = split /\n/, shift; my $o = '';
    while (@l) {
        my $l = shift @l;
        if ($l =~ /^\s*$/ || $l =~ m{^</?div}) { next }
        elsif ($l =~ /^<!--\s*demo:\s*([\w-]+)/) { $o .= $on{demo}->($1) }
        elsif ($l =~ /^<!-- cards -->/) { my @r; shift @l while @l && $l[0] !~ /^\|/; push @r, shift @l while @l && $l[0] =~ /^\|/; $o .= cards(@r[2 .. $#r]) }
        elsif ($l =~ /^<!--/) { while ($l !~ /-->/ && @l) { $l = shift @l } }
        elsif ($l =~ m{^</?(?:details|summary)}) { $l =~ s{<summary>(.*?)</summary>}{'<summary>' . inline($1) . '</summary>'}e; $o .= $l =~ m{^</details} ? "</div></details>\n" : $l =~ /summary/ ? $l . "<div>\n" : $l =~ /^<details/ && @l && $l[0] =~ /^<summary>/ ? $l : $l . "<div>\n" }
        elsif ($l =~ m{^<a id="([\w-]+)"></a>$}) { $o .= qq(<span class="spot" id="$1"></span>) }
        elsif ($l =~ /^```(\w*)\s*(?:title="([^"]*)")?/) {
            my ($k, $title) = ($1, $2); my @c; push @c, shift @l while @l && $l[0] !~ /^```\s*$/; shift @l; my $c = join "\n", @c;
            $o .= $k eq 'mermaid' ? diagram($c, $last // '') : code($k, $title, $c);
        } elsif ($l =~ /^(#+) (.+)/) {
            my ($n, $say) = (length $1, $2); my $t = inline($say); my $id = slug($say); $last = plain($t);
            push @toc, [$id, $t, $n] if $n == 2 || $n == 3;
            my $stop = $n == 2 && $t =~ s{^(\d+)\. }{<span class="stop"><span>$1</span></span>} ? ' class="step"' : '';
            $o .= $n == 1 ? "<h1>$t</h1>\n" : qq(<h$n id="$id"$stop>$t<a class="anchor" href="#$id" aria-label=") . esc($last) . qq("><svg viewBox="0 0 16 16" width="16" height="16" aria-hidden="true"><path d="M6.5 9.5a3 3 0 0 0 4.2 0l2.4-2.4a3 3 0 0 0-4.2-4.2l-.9.9m1.5 2.7a3 3 0 0 0-4.2 0L2.900 8.900a3 3 0 0 0 4.200 4.200l.9-.9"/></svg></a></h$n>\n);
        } elsif ($l =~ /^<picture>/) {
            my $p = ''; while (@l) { my $x = shift @l; last if $x =~ m{</picture>}; $p .= $x }
            my ($name, $alt) = $p =~ m{images/(?:ar/)?([\w-]+)-light\.webp"[^>]* alt="([^"]*)"} or die "picture: $p"; $o .= $on{figure}->($name, $alt);
        } elsif ($l =~ m{^!\[([^\]]*)\]\([^)]*images/(?:ar/)?([^)]+)\)$}) { $o .= $on{figure}->($2, esc($1))
        } elsif ($l =~ /^> \[!(\w+)\]/) {
            my $k = lc $1; my @q; push @q, shift(@l) =~ s/^> ?//r while @l && $l[0] =~ /^>/; $o .= qq(<aside class="note $k">) . $on{icon}->({ tip => 'tip', warning => 'warning', caution => 'warning', important => 'shield' }->{$k} // 'note', 20) . qq(<div><p class="kind">$on{note}{$k}</p>) . markdown(join "\n", @q) . "</div></aside>\n";
        } elsif ($l =~ /^\|/) {
            my @r = $l; push @r, shift @l while @l && $l[0] =~ /^\|/;
            my @cells = map { my $row = s/^\|\s*|\s*\|\s*$//gr; $row =~ s/\\\|/\x03/g; [map { my $c = $_; $c =~ s/\x03/|/g; inline($c) } split /\s*\|\s*/, $row, -1] } $r[0], @r[2 .. $#r]; my $head = shift @cells;
            for (@cells) { die "a table row with " . @$_ . " cells, not " . @$head . ": $_->[0]\n" if @$_ != @$head }
            $o .= '<div class="scroll" tabindex="0"><table><thead><tr>' . join('', map { "<th scope=\"col\">$_</th>" } @$head) . '</tr></thead><tbody>' . join('', map { '<tr>' . join('', map { '<td>' . soft($_) . '</td>' } @$_) . '</tr>' } @cells) . "</tbody></table></div>\n";
        } elsif ($l =~ /^(\d+\.|-) (.*)/) {
            my $tag = $1 eq '-' ? 'ul' : 'ol'; my $mark = $tag eq 'ul' ? qr/^- (.*)/ : qr/^\d+\. (.*)/; my @items = ([$2]);
            while (@l) {
                if ($l[0] =~ $mark) { push @items, [$1]; shift @l } elsif ($l[0] =~ /^\s{2,}\S/) { push @{$items[-1]}, shift(@l) =~ s/^\s{1,3}//r }
                elsif ($l[0] =~ /^\s*$/ && @l > 1 && ($l[1] =~ /^\s{2,}\S/ || $l[1] =~ $mark)) { push @{$items[-1]}, shift @l } else { last }
            }
            $o .= "<$tag>" . join('', map { my ($first, @rest) = @$_; my $box = $first =~ s/^\[( |x)\] // ? '<input type="checkbox" disabled> ' : ''; '<li>' . $box . inline($first) . markdown(join "\n", @rest) . '</li>' } @items) . "</$tag>\n";
        } else { my @p = ($l); push @p, shift @l while @l && $l[0] !~ /^\s*$|^```|^\||^#|^<|^(\d+\.|-) /; $o .= '<p>' . inline(join ' ', @p) . "</p>\n" }
    }
    return $o;
}
1;
