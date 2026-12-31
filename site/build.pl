#!/usr/bin/perl
# Builds the website into _site from the templates here and the guides in docs. Needs only Perl.
# Usage: perl site/build.pl
use strict; use warnings; use utf8;
use File::Basename; use File::Path qw(make_path); use File::Copy;
binmode STDOUT, ':encoding(UTF-8)';
my $site = dirname(__FILE__); my $repo = "$site/.."; my $out = "$repo/_site";
my $url = 'https://mohammad657.github.io/flutter-dev-toolkit/'; my $git = 'https://github.com/Mohammad657/flutter-dev-toolkit';
sub slurp { my $f = shift; open my $h, '<:encoding(UTF-8)', $f or die "$f: $!"; local $/; my $t = <$h>; $t =~ s/\r//g; $t =~ s/^\x{FEFF}//; $t }
sub spew { my ($f, $t) = @_; make_path(dirname($f)); open my $h, '>:encoding(UTF-8)', $f or die "$f: $!"; print $h $t }
sub esc { my $t = shift; $t =~ s/&/&amp;/g; $t =~ s/</&lt;/g; $t =~ s/>/&gt;/g; $t =~ s/"/&quot;/g; $t }

my ($root, $lang, @toc); # of the page that is being built

# Width and height, so that the page does not jump while pictures load.
sub size {
    my $f = shift; open my $h, '<:raw', $f or die "$f: $!"; read $h, my $b, 24;
    my ($w, $ht) = $b =~ /^GIF/ ? unpack('x6 v v', $b) : unpack('x16 N N', $b);
    return qq(width="$w" height="$ht");
}
sub image {
    my ($root, $name, $alt) = @_;
    # The windows in the pictures have the language of the page.
    $name = "ar/$name" if $lang eq 'ar' && (-e "$repo/docs/images/ar/$name" || -e "$repo/docs/images/ar/$name-light.png");
    my $one = sub { my ($file, $class) = @_; qq(<img$class src="${root}assets/$file" alt="$alt" loading="lazy" ) . size("$repo/docs/images/$file") . '>' };
    return $one->($name, '') if $name =~ /\./;
    return $one->("$name-light.png", ' class="on-light"') . $one->("$name-dark.png", ' class="on-dark"');
}

sub highlight {
    my ($lang, $code) = @_; my $o = '';
    my $words = $lang eq 'dart' ? 'import|class|extends|const|final|factory|super|this|return|async|await|if|throw|switch|void|required|is' : $lang eq 'json' ? 'true|false|null' : '(?!)';
    my $comment = $lang eq 'dart' ? '//[^\n]*' : $lang eq 'powershell' ? '\#[^\n]*' : '(?!)';
    while ($code =~ /\G(?:($comment)|("(?:[^"\\\n]|\\.)*"(?=\s*:))|("(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)*')|\b($words)\b|\b(\d+(?:\.\d+)?)\b|(\w+|.))/gs) {
        my ($class, $t) = defined $1 ? ('c', $1) : defined $2 ? ('k', $2) : defined $3 ? ('s', $3) : defined $4 ? ('w', $4) : defined $5 ? ('n', $5) : ('', $6);
        $o .= $class ? qq(<span class="$class">) . esc($t) . '</span>' : esc($t);
    }
    return $o;
}

# ---- Markdown: the parts of it that the guides use ----
sub link_to {
    my $l = shift; return $l if $l =~ /^(https?:|#)/;
    return "$git/blob/main/$1" if $l =~ m{^(?:\.\./)+((?:CONTRIBUTING|examples|flutter_auth_gen).*)$};
    $l =~ s/README\.md/index.html/; $l =~ s/\.md/.html/; return $l;
}
sub inline {
    my $t = shift; my @code;
    $t =~ s/`([^`]+)`/push @code, '<code dir="ltr">' . esc($1) . '<\/code>'; "\x01$#code\x02"/ge;
    $t = esc($t);
    $t =~ s/\[([^\]]+)\]\(([^)]+)\)/'<a href="' . link_to($2) . "\">$1<\/a>"/ge;
    $t =~ s/\*\*(.+?)\*\*/<strong>$1<\/strong>/g;
    $t =~ s/\x01(\d+)\x02/$code[$1]/g;
    return $t;
}
sub sequence { # a Mermaid sequence diagram as a picture
    my @l = split /\n/, shift; my (@who, %x, $s); my $y = 74; my $n = 0;
    for (@l) { if (/participant (\w+)/) { $x{$1} = 90 + 270 * @who; push @who, $1 } }
    for (@l) {
        next unless /(\w+)(--?>>)(\w+): (.+)/; my ($a, $d, $b, $text) = ($x{$1}, $2, $x{$3}, esc($4)); my $dir = $b > $a ? 1 : -1; $y += 44;
        my $kind = $text =~ /^401/ ? 'bad' : $text =~ /refresh|new tokens/ ? 'new' : 'ok';
        $s .= sprintf '<g class="%s"><line x1="%d" y1="%d" x2="%d" y2="%d"%s/><path d="M%d %d l%d -5 v10 z"/><text x="%d" y="%d">%s</text></g>', $kind, $a, $y, $b - 8 * $dir, $y, $d eq '-->>' ? ' stroke-dasharray="5 4"' : '', $b, $y, -9 * $dir, ($a + $b) / 2, $y - 8, $text;
    }
    my $h = $y + 30; my $w = 180 + 270 * (@who - 1); my $lanes = '';
    $lanes .= qq(<line class="lane" x1="$x{$_}" y1="50" x2="$x{$_}" y2="$h"/><rect x=") . ($x{$_} - 62) . qq(" y="12" width="124" height="38" rx="8"/><text class="who" x="$x{$_}" y="36">$_</text>) for @who;
    return qq(<div class="scroll" dir="ltr"><svg class="sequence" viewBox="0 0 $w $h" role="img" aria-label="Token refresh, step by step">$lanes$s</svg></div>\n);
}
sub blocks {
    my @l = split /\n/, shift; my $o = '';
    while (@l) {
        my $l = shift @l;
        next if $l =~ /^\s*$/ || $l =~ m{^</?div};
        if ($l =~ /^```(\w*)/) {
            my $k = $1; my @c; push @c, shift @l while @l && $l[0] !~ /^```/; shift @l; my $c = join "\n", @c;
            $o .= $k eq 'mermaid' ? sequence($c) : qq(<div class="code" dir="ltr"><pre><code>) . highlight($k, $c) . "</code></pre></div>\n";
        } elsif ($l =~ /^(#+) (.+)/) {
            my ($n, $t) = (length $1, inline($2)); my $id = lc $2; $id =~ s/[^\w\s-]//g; $id =~ s/\s/-/g;
            push @toc, [$id, $t] if $n == 2;
            $o .= $n == 1 ? "<h1>$t</h1>\n" : qq(<h$n id="$id">$t<a class="anchor" href="#$id" aria-hidden="true" tabindex="-1">#</a></h$n>\n);
        } elsif ($l =~ /^<picture>/) {
            my $p = ''; while (@l) { my $x = shift @l; last if $x =~ m{</picture>}; $p .= $x }
            my ($name, $alt) = $p =~ m{images/(?:ar/)?([\w-]+)-light\.png" alt="([^"]*)"} or die $p; $o .= '<figure class="shot">' . image($root, $name, $alt) . "</figure>\n";
        } elsif ($l =~ m{^!\[([^\]]*)\]\([^)]*images/(?:ar/)?([^)]+)\)}) { $o .= '<figure class="shot">' . image($root, $2, esc($1)) . "</figure>\n"
        } elsif ($l =~ /^> \[!(\w+)\]/) {
            my $k = lc $1; my @q; push @q, shift(@l) =~ s/^> ?//r while @l && $l[0] =~ /^>/; $o .= qq(<aside class="note $k">) . blocks(join "\n", @q) . "</aside>\n";
        } elsif ($l =~ /^\|/) {
            my @r = $l; push @r, shift @l while @l && $l[0] =~ /^\|/;
            my @cells = map { [map { inline($_) } split /\s*\|\s*/, s/^\|\s*|\s*\|\s*$//gr, -1] } $r[0], @r[2 .. $#r]; my $head = shift @cells;
            $o .= '<div class="scroll"><table><thead><tr>' . join('', map { "<th>$_</th>" } @$head) . '</tr></thead><tbody>' . join('', map { '<tr>' . join('', map { "<td>$_</td>" } @$_) . '</tr>' } @cells) . "</tbody></table></div>\n";
        } elsif ($l =~ /^(\d+\.|-) (.*)/) {
            my $tag = $1 eq '-' ? 'ul' : 'ol'; my $mark = $tag eq 'ul' ? qr/^- (.*)/ : qr/^\d+\. (.*)/; my @items = ([$2]);
            while (@l) {
                if ($l[0] =~ $mark) { push @items, [$1]; shift @l } elsif ($l[0] =~ /^\s{2,}\S/) { push @{$items[-1]}, shift(@l) =~ s/^\s{1,3}//r }
                elsif ($l[0] =~ /^\s*$/ && @l > 1 && ($l[1] =~ /^\s{2,}\S/ || $l[1] =~ $mark)) { push @{$items[-1]}, shift @l } else { last }
            }
            $o .= "<$tag>" . join('', map { my ($first, @rest) = @$_; '<li>' . inline($first) . blocks(join "\n", @rest) . '</li>' } @items) . "</$tag>\n";
        } else { my @p = ($l); push @p, shift @l while @l && $l[0] !~ /^\s*$|^```|^\||^#|^<|^(\d+\.|-) /; $o .= '<p>' . inline(join ' ', @p) . "</p>\n" }
    }
    return $o;
}

# ---- Pages ----
my ($auth) = slurp("$repo/flutter_auth_gen/setup.txt") =~ /^Version=(.+)$/m; my ($sdk) = slurp("$repo/android_sdk_manager/setup.txt") =~ /^Version=(.+)$/m;
my $layout = slurp("$site/layout.html");
# [[English||Arabic]] in a template gives the text of the language.
sub fill {
    my ($t, %v) = @_; my $i = $lang eq 'ar' ? 1 : 0;
    $t =~ s/\[\[(.*?)\|\|(.*?)\]\]/$i ? $2 : $1/gse;
    $t =~ s/\{\{image ([\w-]+) "([^"]*)"\}\}/image($root, $1, $2)/ge;
    $t =~ s/\{\{code (\w+) ([\w.]+)\}\}/my ($l, $f) = ($1, $2); highlight($l, slurp("$site\/snippets\/$f") =~ s{\n+$}{}r)/ge;
    $t =~ s/\{\{(\w+)\}\}/exists $v{$1} ? $v{$1} : die "no value for $1"/ge;
    return $t;
}
my @map;
sub page {
    my ($path, $title, $about, $body, $kind) = @_; my $ar = $lang eq 'ar'; (my $plain = $path) =~ s{^ar/}{};
    my %v = (root => $root, home => $root . ($ar ? 'ar/' : ''), git => $git, auth => $auth, sdk => $sdk, title => $title, about => esc($about), kind => $kind, lang => $lang, dir => $ar ? 'rtl' : 'ltr',
        url => $url, self => $url . ($path =~ s/index\.html$//r), en => $url . ($plain =~ s/index\.html$//r), arabic => "${url}ar/" . ($plain =~ s/index\.html$//r), other => $root . ($ar ? '' : 'ar/') . $plain);
    $v{body} = fill($body, %v);
    spew("$out/$path", fill($layout, %v)); push @map, $v{self};
}
my @docs = (['index', 'README', 'Overview', 'نظرة عامة'], ['quick-start', 'quick-start', 'Quick start', 'البداية السريعة'], ['auth-generator', 'auth-generator', 'Flutter Auth Generator', 'Flutter Auth Generator'],
    ['auth-test-servers', 'auth-test-servers', 'Auth Test Servers', 'Auth Test Servers'], ['android-sdk-manager', 'android-sdk-manager', 'Android SDK Manager', 'Android SDK Manager'], ['project-doctor', 'project-doctor', 'Project Doctor', 'Project Doctor'], ['workspace', 'workspace', 'Workspace', 'مساحة العمل'], ['environment-manager', 'environment-manager', 'Flutter Environment Manager', 'Flutter Environment Manager'], ['api-contracts', 'api-contracts', 'API contracts', 'عقود الـ API'], ['troubleshooting', 'troubleshooting', 'Troubleshooting', 'حل المشاكل']);
my %about = (en => 'Three free Windows tools for Flutter: prepare Android, generate an app with working sign-in, and test it on a local backend.', ar => 'ثلاث أدوات ويندوز مجانية لـ Flutter: تجهيز Android، وإنشاء تطبيق بتسجيل دخول كامل، وتجربته على سيرفر محلي.');
for (['en', ''], ['ar', 'ar/']) {
    ($lang, my $dir) = @$_; my $n = $lang eq 'ar' ? 3 : 2;
    $root = $lang eq 'ar' ? '../' : '';
    page("${dir}index.html", $lang eq 'ar' ? 'Flutter Dev Toolkit: أدوات ويندوز لمطوري Flutter' : 'Flutter Dev Toolkit: Windows tools for Flutter developers', $about{$lang}, slurp("$site/home.html"), 'home');
    $root = $lang eq 'ar' ? '../../' : '../';
    for my $i (0 .. $#docs) {
        my $d = $docs[$i]; my $file = 'docs/' . ($lang eq 'ar' ? 'ar/' : '') . "$d->[1].md"; @toc = ();
        my $html = blocks(slurp("$repo/$file")); my ($about) = $html =~ m{<p>(.*?)</p>}s; $about =~ s/<[^>]+>//g; $about =~ s/&quot;/"/g; $about =~ s/&amp;/&/g;
        my $nav = join '', map { '<li><a href="' . "$_->[0].html" . '"' . ($_ == $d ? ' aria-current="page"' : '') . ">$_->[$n]</a></li>" } @docs;
        my $toc = join '', map { qq(<li><a href="#$_->[0]">$_->[1]</a></li>) } @toc;
        my $step = sub { my ($j, $c, $t) = @_; $j < 0 || $j > $#docs ? '<span></span>' : qq(<a class="$c" href="$docs[$j][0].html"><small>$t</small>$docs[$j][$n]</a>) };
        my $body = slurp("$site/doc.html"); my %p = (NAV => $nav, TOC => $toc, HERE => $d->[$n], CONTENT => $html, EDIT => "$git/edit/main/$file", PREV => $step->($i - 1, 'prev', '[[Previous||السابق]]'), NEXT => $step->($i + 1, 'next', '[[Next||التالي]]'));
        # Guides may contain {{id}}, which is not for the template.
        $p{CONTENT} =~ s/\{\{/&#123;&#123;/g; $body =~ s/%(\w+)%/$p{$1}/g;
        page("${dir}docs/$d->[0].html", "$d->[$n] · Flutter Dev Toolkit", $about, $body, 'doc');
    }
}
make_path("$out/assets/ar"); copy($_, "$out/assets/ar/") or die "$_: $!" for glob("$repo/docs/images/ar/*");
copy($_, "$out/assets/") or die "$_: $!" for grep({ -f } glob("$repo/docs/images/*")), "$site/style.css", "$site/site.js", "$site/favicon.svg";
spew("$out/sitemap.xml", qq(<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">) . join('', map { "<url><loc>$_</loc></url>" } @map) . "</urlset>\n");
spew("$out/.nojekyll", '');
# Every local link and picture must exist.
my $bad = 0;
for my $f (glob("$out/*.html"), glob("$out/*/*.html"), glob("$out/*/*/*.html")) {
    my $t = slurp($f); my $d = dirname($f);
    while ($t =~ /(?:href|src)="([^"#]*)(?:#([^"]*))?"/g) {
        my ($l, $a) = ($1, $2); next if $l =~ /^(https?:|data:)/; my $to = $l eq '' ? $f : "$d/$l"; $to .= 'index.html' if $to =~ m{/$};
        if (!-e $to) { print "broken: $f -> $l\n"; $bad++; next }
        if ($a && slurp($to) !~ /id="\Q$a\E"/) { print "no anchor: $f -> $l#$a\n"; $bad++ }
    }
}
print scalar(@map), " pages\n"; exit($bad ? 1 : 0);
