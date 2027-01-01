#!/usr/bin/perl
# Builds the website into _site from the guides in docs and the templates here. Needs only Perl, which comes with Git for Windows.
# Usage: perl site/build.pl          then: perl site/serve.pl
use strict; use warnings; use utf8;
use File::Basename; use File::Path qw(make_path remove_tree); use File::Copy; use File::Spec; use Digest::MD5 qw(md5_hex); use JSON::PP;
use FindBin; use lib "$FindBin::Bin/lib"; use Highlight qw(highlight esc); use Markdown qw(markdown plain); use Icons qw(icon);
binmode STDOUT, ':encoding(UTF-8)'; binmode STDERR, ':encoding(UTF-8)';
my $site = $FindBin::Bin; my $repo = dirname($site); my $out = "$repo/_site";
sub slurp { my $f = shift; open my $h, '<:encoding(UTF-8)', $f or die "$f: $!\n"; local $/; my $t = <$h>; $t =~ s/\r//g; $t =~ s/^\x{FEFF}//; $t }
sub spew { my ($f, $t) = @_; make_path(dirname($f)); open my $h, '>:raw:encoding(UTF-8)', $f or die "$f: $!\n"; print $h $t }
my $json = JSON::PP->new->canonical;
my %brand = slurp("$site/brand.txt") =~ /^(\w+)=(.+?)\s*$/mg; $brand{$_} or die "site/brand.txt: no $_\n" for qw(Name Logo RouteIsLogo Repository);
my ($owner, $repository) = split m{/}, $brand{Repository}; my $host = lc($owner) . '.github.io'; my $base = "/$repository/"; my $url = "https://$host$base"; my $git = "https://github.com/$brand{Repository}";

# ---- What there is ----
my ($lang, $root, $here); # of the page that is being built: en or ar, the way to the top folder, and its path
sub ar { $lang eq 'ar' } sub say_ { ar() ? $_[1] : $_[0] }
my ($version) = slurp("$repo/installer/setup.txt") =~ /^Version=(.+)$/m;
my (@pages, @sections, %page);
for (split /\n/, slurp("$site/nav.txt")) {
    next if /^#|^\s*$/; if (/^\[(.+?) \| (.+)\]$/) { push @sections, { en => $1, ar => $2, pages => [] }; next }
    my ($name, $en, $arabic, @more) = split /\s*\|\s*/; my %p = (name => $name, en => $en, ar => $arabic, section => $sections[-1]); for (@more) { $p{tool} = $1 if /^:(\w+)/; $p{file} = $1 if /^<(.+)/ }
    ($p{html} = "docs/$name.html") =~ s/README\.html$/index.html/; push @pages, \%p; push @{ $sections[-1]{pages} }, \%p; $page{$name} = \%p;
}
sub source { my ($p) = @_; return ar() ? "docs/ar/$p->{name}.md" : $p->{file} // "docs/$p->{name}.md" }
my %by_file; for my $p (@pages) { $by_file{"docs/$p->{name}.md"} = $by_file{"docs/ar/$p->{name}.md"} = $p; $by_file{ $p->{file} } = $p if $p->{file} }
sub address { my ($p) = @_; $root . (ar() ? 'ar/' : '') . $p->{html} }

# ---- Pictures ----
sub size { # width and height, so that the page does not jump while pictures load
    my $f = shift; open my $h, '<:raw', $f or die "$f: $!\n"; read $h, my $b, 64;
    my ($w, $t) = $b =~ /^GIF/ ? unpack('x6 v v', $b) : $b =~ /^\x89PNG/ ? unpack('x16 N N', $b) : $b =~ /^RIFF....WEBPVP8X/s ? map { $_ + 1 } map { unpack 'V', substr($b, $_, 3) . "\0" } (24, 27) : $b =~ /^RIFF....WEBPVP8 /s ? map { $_ & 0x3fff } unpack('x26 v v', $b) : $b =~ /<svg/ ? (0, 0) : die "size of $f";
    return ($w, $t);
}
sub picture { # name without "-light.webp", or a whole file name. The windows in the pictures have the language of the page.
    my ($name, $alt, $eager) = @_; my @files = $name =~ /\./ ? ($name) : ("$name-light.webp", "$name-dark.webp"); my $folder = ar() && -e "$repo/docs/images/ar/$files[0]" ? 'ar/' : ''; my @o;
    for (@files) { my ($w, $h) = size("$repo/docs/images/$folder$_"); my $class = /-light\.webp$/ ? 'on-light' : /-dark\.webp$/ ? 'on-dark' : ''; push @o, qq(<img class="$class" src="${root}assets/$folder$_" alt="$alt" width="$w" height="$h" ) . ($eager ? 'fetchpriority="high" ' : 'loading="lazy" ') . 'decoding="async">' }
    return join '', @o;
}

# ---- Templates: [[English||Arabic]], {{name}}, {{image name "text"}}, {{code language file}}, {{link page}}, {{demo name}} ----
my %stamp; sub asset { my $f = shift; $stamp{$f} //= substr md5_hex(do { open my $h, '<:raw', "$site/$f" or die "$f: $!\n"; local $/; <$h> }), 0, 8; "${root}assets/$f?$stamp{$f}" }
sub fill {
    my ($t, %v) = @_; my $i = ar() ? 1 : 0;
    $t =~ s/\{\{demo ([\w-]+)\}\}/demo($1)/ge;
    $t =~ s/\[\[(.*?)\|\|(.*?)\]\]/$i ? $2 : $1/gse;
    $t =~ s/\{\{image ([\w.-]+) "([^"]*)"( now)?\}\}/picture($1, $2, $3)/ge;
    $t =~ s/\{\{code (\w+) ([\w.\/-]+)\}\}/my ($l, $f) = ($1, $2); highlight($l, slurp(-e "$site\/snippets\/$f" ? "$site\/snippets\/$f" : "$repo\/$f") =~ s{\n+$}{}r)/ge;
    $t =~ s/\{\{asset ([\w.\/-]+)\}\}/asset($1)/ge;
    $t =~ s/\{\{icon ([\w-]+)(?: (\d+))?\}\}/icon($1, $2)/ge; $t =~ s/\{\{logo (\w+)(?: (\d+))?\}\}/logo($1, $2)/ge;
    $t =~ s/\{\{link ([\w\/-]+)\}\}/address($page{$1} or die "no page $1\n")/ge;
    $t =~ s/\{\{(\w+)\}\}/exists $v{$1} ? $v{$1} : die "no value for $1 in $here\n"/ge;
    return $t;
}
# The glass picture at the head of a page: by page, else by tool, else by section.
my %glass = (workspace => 'globe', generator => 'app', servers => 'server', sdk => 'blocks', doctor => 'wheels', 'api-contracts' => 'contract', 'tutorials/import-openapi' => 'contract', 'tutorials/import-postman' => 'contract', 'tutorials/features-from-a-contract' => 'contract', 'tutorials/generate-an-app' => 'app', 'tutorials/connect-a-test-server' => 'server', 'tutorials/expired-tokens' => 'server', 'tutorials/failed-refresh' => 'server', 'tutorials/mock-backend' => 'server', 'tutorials/set-up-flutter' => 'blocks', 'tutorials/diagnose-a-project' => 'wheels', 'tutorials/move-to-the-real-backend' => 'globe', 'tutorials/automate-with-the-cli' => 'terminal', installation => 'blocks', platforms => 'blocks', downloads => 'blocks', cli => 'terminal', automation => 'terminal', 'generator-options' => 'app', 'server-options' => 'server', architecture => 'wheels', troubleshooting => 'wheels');
sub glass { my ($p) = @_; my $g = $glass{ $p->{name} } // ($p->{tool} && $glass{ $p->{tool} }) || 'ribbon'; qq(<img class="glass" src="${root}assets/glass/$g.webp" alt="" width="440" height="440" fetchpriority="high">) }
my %logo = (workspace => 'icon-workspace.png', generator => 'icon-auth.png', servers => 'icon-server.png', sdk => 'icon-sdk.png', doctor => 'icon-doctor.png');
sub logo { my ($tool, $size) = @_; $size ||= 24; qq(<img class="logo" src="${root}assets/$logo{$tool}" alt="" width="$size" height="$size">) }
sub demo { my $f = "$site/demos/$_[0].html"; return qq(<section class="demo" data-demo="$_[0]">) . slurp($f) . "</section>\n" }

# Cloudflare Web Analytics counts visits without cookies. Its token is public, as it is in every page. Without site/analytics.txt nothing is counted,
# and the script counts only at the address of the website, so a preview or a copy of the repository sends nothing.
my ($token) = -e "$site/analytics.txt" ? slurp("$site/analytics.txt") =~ /^([0-9a-f]{32})$/m : ();
my $count = $token ? qq(<script>if(location.hostname==='$host'){var s=document.createElement('script');s.type='module';s.src='https://static.cloudflareinsights.com/beacon.min.js';s.dataset.cfBeacon='{"token":"$token"}';document.head.append(s)}</script>) : '';
my $layout = slurp("$site/layout.html"); my @map;
sub page {
    my ($path, $title, $about, $body, $kind, %more) = @_; my $plain = $path =~ s{^ar/}{}r; my $web = sub { $url . ($_[0] =~ s/index\.html$//r) }; my $lost = $kind eq 'missing';
    my %v = (root => $root, home => $root . (ar() ? 'ar/' : ''), base => $base, git => $git, version => $version, brand => esc($brand{Name}), logo => asset($brand{Logo}), ending => $brand{RouteIsLogo} eq 'yes' ? say_('It was the logo all along.', 'هذا هو الشعار نفسه.') : say_('That is the whole way.', 'هذا هو الطريق كله.'), title => esc($title), about => esc($about), kind => $kind, night => '', homestyle => $kind eq "home" ? q(<link rel="stylesheet" href=") . asset("home.css") . q(">) : "", homescript => $kind eq "home" ? q(<script src=") . asset("home.js") . q(" defer></script>) : "", lang => $lang, dir => ar() ? 'rtl' : 'ltr', url => $url, self => $web->($path), en => $web->($plain), arabic => $web->("ar/$plain"),
        other => $root . (ar() ? '' : 'ar/') . ($lost ? 'index.html' : $plain), robots => $lost ? '<meta name="robots" content="noindex">' : '', tool => $more{tool} // '', data => $json->encode($more{data} // { '@context' => 'https://schema.org', '@type' => 'WebSite', name => $brand{Name}, url => $url }), releases => releases(), theme => asset('style.css'), count => $count, counted => $token ? say_(' The website counts visits with Cloudflare Web Analytics, without cookies.', ' يعدّ الموقع الزيارات عبر Cloudflare Web Analytics، دون cookies.') : '', script => asset('site.js'), demos => asset('demos.js'));
    spew("$out/$path", fill($layout =~ s/\{\{body\}\}/fill($body, %v)/er, %v)); push @map, [$v{self}, $v{en}, $v{arabic}] unless $lost;
}

# ---- Text from other files, so that nothing is written twice ----
sub releases { # the newest version of the changelog that is released
    my ($text) = slurp($repo . (ar() ? '/docs/ar/changelog.md' : '/CHANGELOG.md')) =~ /^## (\d.+?)(?=^## )/ms or die "changelog\n"; my ($head, @points) = split /\n+/, $text; @points = grep { /^- / } @points;
    local $Markdown::on{link} = sub { $_[0] }; return '<h3>' . esc($head) . '</h3>' . markdown(join "\n", @points[0 .. (@points > 5 ? 4 : $#points)]);
}
my @words; # for the search
sub index_page {
    my ($p, $html) = @_; $html =~ s{<span class="stop"><span>(\d+)</span></span>}{$1. }g; $html =~ s{<section class="demo".*?</section>\n}{}gs; my @parts = split /(?=<h[1-3][ >])/, $html;
    for (@parts) { my ($id) = /^<h[23] id="([^"]+)"/; my ($head) = m{^<h[1-3][^>]*>(.*?)(?:<a class="anchor".*?)?</h[1-3]>}s; next unless defined $head; my $text = $_ =~ s{^<h[1-3].*?</h[1-3]>}{}sr; $text =~ s{<svg.*?</svg>|<section class="demo".*?</section>|<script.*?</script>}{ }gs; $text =~ s/<[^>]+>/ /g; $text = plain($text) =~ s/\s+/ /gr; push @words, [$p->{html} . ($id ? "#$id" : ''), $p->{$lang}, plain($head), substr($text, 0, 900)] }
}

# ---- Every page in both languages ----
my $doc = slurp("$site/doc.html"); remove_tree($out, { keep_root => 1 });
my %note = (note => ['Note', 'ملاحظة'], tip => ['Tip', 'نصيحة'], important => ['Important', 'مهم'], warning => ['Warning', 'تحذير'], caution => ['Caution', 'انتبه']);
for my $l ('en', 'ar') {
    $lang = $l; my $dir = ar() ? 'ar/' : ''; @words = (); my $i = ar() ? 1 : 0;
    $root = ar() ? '../' : ''; $here = "${dir}index.html";
    page($here, "$brand{Name}: " . say_('from an API contract to a tested Flutter app', 'من عقد الـ API إلى تطبيق Flutter مجرَّب'),
        say_('Free, open-source tools for Flutter: generate an app with working sign-in, test it on a local backend, prepare Android, and check whether a project fits your computer.', 'أدوات مجانية ومفتوحة المصدر لـ Flutter: أنشئ تطبيقًا بتسجيل دخول كامل، وجرّبه على سيرفر محلي، وجهّز Android، وافحص هل يناسب المشروع جهازك.'),
        slurp("$site/home.html"), 'home', data => { '@context' => 'https://schema.org', '@type' => 'SoftwareApplication', name => $brand{Name}, applicationCategory => 'DeveloperApplication', operatingSystem => 'Windows 10, Windows 11, Linux, macOS 14', softwareVersion => $version, url => $url, downloadUrl => "$git/releases/latest", license => "$git/blob/main/LICENSE", offers => { '@type' => 'Offer', price => '0', priceCurrency => 'USD' } });
    for my $n (0 .. $#pages) {
        my $p = $pages[$n]; $here = $dir . $p->{html}; $root = '../' x ($here =~ tr{/}{}); my $file = source($p); my $from = dirname($file); $from = '' if $from eq '.'; @Markdown::toc = ();
        $Markdown::on{note} = { map { $_ => $note{$_}[$i] } keys %note };
        $Markdown::on{picture} = sub { my $q = $page{ $_[0] =~ s{\.md.*}{}r } // {}; $q->{tool} ? $q->{name} eq 'android-sdk-manager' ? icon('cube', 24) : $q->{name} eq 'api-contracts' ? icon('contract', 24) : logo($q->{tool}, 28) : '' }; $Markdown::on{icon} = \&icon; $Markdown::on{logo} = \&logo; $Markdown::on{demo} = \&demo; $Markdown::on{figure} = sub { qq(<figure class="shot">) . picture(@_) . qq(</figure>\n) };
        $Markdown::on{link} = sub {
            my $to = shift; return $to if $to =~ /^(?:https?:|#|mailto:)/; my ($path, $spot) = $to =~ /^([^#]*)(#.*)?$/; $spot //= '';
            my @way; for (split m{/}, ($from ? "$from/" : '') . $path) { if ($_ eq '..') { pop @way } elsif ($_ ne '.' && $_ ne '') { push @way, $_ } } my $full = join '/', @way;
            return address($by_file{$full}) . $spot if $by_file{$full}; die "$file: there is no $full\n" unless -e "$repo/$full"; return "$git/" . (-d "$repo/$full" ? 'tree' : 'blob') . "/main/$full$spot";
        };
        my $html = eval { markdown(slurp("$repo/$file")) } // die "$file: $@"; my ($about) = $html =~ m{<p>(.*?)</p>}s; $about = plain($about // ''); $about = substr($about, 0, 157) . '…' if length $about > 160;
        # A long table of contents helps nobody, so deeper headings are left out then.
        my @toc = @Markdown::toc; @toc = grep { $_->[2] == 2 } @toc if @toc > 16;
        my %sign = ('Get started' => 'start', Tools => 'tools', Tutorials => 'book', Reference => 'terminal', 'Help and project' => 'help');
        my $side = join '', map { my $s = $_; '<details' . ($s == $p->{section} || $s->{en} =~ /^(Get started|Tools)$/ ? ' open' : '') . '><summary>' . icon($sign{$s->{en}}, 18) . '<span>' . $s->{$lang} . '</span>' . icon('chevron', 16) . '</summary><ul>' . join('', map { '<li' . ($_->{tool} && $_->{name} !~ /^(workspace|auth-generator|auth-test-servers|environment-manager|project-doctor|api-contracts)$/ ? ' class="sub"' : '') . '><a' . ($_->{tool} ? " data-tool=\"$_->{tool}\"" : '') . ' href="' . address($_) . '"' . ($_ == $p ? ' aria-current="page"' : '') . '>' . ($_->{tool} && $_->{name} =~ /^(workspace|auth-generator|auth-test-servers|environment-manager|project-doctor)$/ ? logo($_->{tool}, 18) : $_->{name} eq 'api-contracts' ? icon('contract', 18) : '') . "<span>$_->{$lang}</span></a></li>" } @{ $s->{pages} }) . '</ul></details>' } @sections;
        my $step = sub { my ($k, $c, $t) = @_; $k < 0 || $k > $#pages ? '<span></span>' : qq(<a class="$c" rel="$c" href=") . address($pages[$k]) . qq("><small>$t</small>$pages[$k]{$lang}</a>) };
        my ($first, $rest) = $html =~ m{\A(.*?</h1>\n(?:<p>.*?</p>\n)?)(.*)\z}s;
        $html = '<header class="head">' . "<div>$first</div></header>\n$rest";
        # The learning path, from installing to the real backend. A page of a tool stands at the step that it belongs to.
        my @path = (['installation', 'Install', 'التثبيت'], ['tutorials/generate-an-app', 'Generate', 'الإنشاء'], ['tutorials/connect-a-test-server', 'Test server', 'السيرفر'], ['tutorials/expired-tokens', 'Tokens', 'التوكن'], ['tutorials/import-openapi', 'Contract', 'العقد'], ['tutorials/diagnose-a-project', 'Diagnose', 'التشخيص'], ['tutorials/move-to-the-real-backend', 'Real backend', 'السيرفر الحقيقي']);
        my %at = ('quick-start' => 0, installation => 0, 'auth-generator' => 1, 'auth-test-servers' => 2, 'tutorials/failed-refresh' => 3, 'api-contracts' => 4, 'project-doctor' => 5); $at{ $path[$_][0] } = $_ for 0 .. $#path; my $now = $at{ $p->{name} };
        my $path = !defined $now ? '' : '<nav class="path" aria-label="[[Learning path||مسار التعلّم]]"><p>[[Learning path · step ||مسار التعلّم · الخطوة ]]' . ($now + 1) . '[[ of || من ]]' . @path . '</p><ol>' . join('', map { '<li' . ($_ < $now ? ' class="past"' : '') . '><a href="' . address($page{ $path[$_][0] }) . '"' . ($_ == $now ? ' aria-current="step"' : '') . '>' . $path[$_][$i + 1] . '</a></li>' } 0 .. $#path) . '</ol></nav>';
        my %p = (PATH => $path, NAV => $side, TOC => join('', map { qq(<li class="d$_->[2]"><a href="#$_->[0]">$_->[1]</a></li>) } @toc), HERE => $p->{$lang}, SECTION => $p->{section}{$lang}, CONTENT => $html, EDIT => "$git/edit/main/$file", PREV => $step->($n - 1, 'prev', '[[Previous||السابق]]'), NEXT => $step->($n + 1, 'next', '[[Next||التالي]]'));
        index_page($p, $html); # Guides may contain {{id}} and [[ ]], which are not for the template. Demos are templates.
        $p{CONTENT} =~ s{(<section class="demo".*?</section>\n)|\{\{|\[\[}{defined $1 ? $1 : $& eq '[[' ? '&#91;&#91;' : '&#123;&#123;'}gse;
        my $crumb = sub { my ($k, $name, $to) = @_; { '@type' => 'ListItem', position => $k, name => $name, $to ? (item => $to) : () } };
        page($here, $p->{name} eq 'README' ? say_('Documentation', 'التوثيق') . " · $brand{Name}" : "$p->{$lang} · $brand{Name}", $about, $doc =~ s/%(\w+)%/$p{$1}/gr, 'doc', tool => $p->{tool}, data => { '@context' => 'https://schema.org', '@type' => 'BreadcrumbList', itemListElement => [$crumb->(1, say_('Documentation', 'التوثيق'), $url . $dir . 'docs/'), $crumb->(2, $p->{section}{$lang}), $crumb->(3, $p->{$lang}, $url . $here)] });
    }
    spew("$out/assets/search-$lang.json", $json->encode(\@words));
}
# GitHub Pages shows this file for every address that does not exist, so its links start at the top.
($lang, $root, $here) = ('en', $base, '404.html'); page($here, "Page not found · $brand{Name}", 'This page does not exist.', slurp("$site/lost.html"), 'missing');

# ---- Files beside the pages ----
make_path("$out/assets/ar"); make_path("$out/assets/glass"); copy($_, "$out/assets/glass/") or die "$_: $!" for glob("$repo/docs/images/glass/*"); copy($_, "$out/assets/ar/") or die "$_: $!" for grep { -f } glob("$repo/docs/images/ar/*");
copy($_, "$out/assets/") or die "$_: $!" for grep { -f } glob("$repo/docs/images/*"), map { "$site/$_" } $brand{Logo}, qw(style.css site.js demos.js home.css glass.js home.js);
if (-d "$site/fonts") { make_path("$out/assets/fonts"); copy($_, "$out/assets/fonts/") or die "$_: $!" for glob("$site/fonts/*") }
{ # Real files of the example app, for the project explorer
    my %files; for my $f (split /\n/, slurp("$site/demos/explorer.txt")) { next if $f =~ /^#|^\s*$/; my ($path, $en, $arabic) = split /\s*\|\s*/, $f; my $code = slurp("$repo/examples/shop_app/$path"); $files{$path} = { en => $en, ar => $arabic, html => highlight($path =~ /dart$/ ? 'dart' : $path =~ /json$/ ? 'json' : 'yaml', $code =~ s/\n+$//r) } }
    spew("$out/assets/explorer.json", $json->encode(\%files));
}
spew("$out/sitemap.xml", qq(<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">\n) . join('', map { qq(<url><loc>$_->[0]</loc><xhtml:link rel="alternate" hreflang="en" href="$_->[1]"/><xhtml:link rel="alternate" hreflang="ar" href="$_->[2]"/></url>\n) } @map) . "</urlset>\n");
spew("$out/robots.txt", "User-agent: *\nAllow: /\nSitemap: ${url}sitemap.xml\n"); spew("$out/.nojekyll", '');

# ---- Every local link, picture and heading must exist ----
my $bad = 0; my @all; my @look = ($out); while (my $d = shift @look) { for (glob("$d/*")) { -d $_ ? push @look, $_ : /\.html$/ ? push @all, $_ : () } } my %ids;
my $ids = sub { my $f = shift; $ids{$f} //= do { my %h; my $t = slurp($f); $h{$1}++ while $t =~ /\sid="([^"]+)"/g; \%h } };
for my $f (@all) {
    my $t = slurp($f) =~ s{<pre.*?</pre>}{}gsr; my $d = dirname($f);
    for my $twice (grep { $ids->($f)->{$_} > 1 } keys %{ $ids->($f) }) { print "two of the same id: $f #$twice\n"; $bad++ }
    while ($t =~ /(?:href|src)="([^"#]*)(?:#([^"]*))?"/g) {
        my ($l, $a) = ($1, $2); next if $l =~ /^(?:https?:|data:|mailto:)/; $l =~ s/\?.*//; my $to = $l eq '' ? $f : $l =~ m{^\Q$base\E(.*)} ? "$out/$1" : "$d/$l"; $to .= '/index.html' if -d $to; $to =~ s{//}{/}g;
        1 while $to =~ s{[^/]+/\.\./}{}; if (!-e $to) { print "broken: $f -> $l\n"; $bad++; next }
        if (defined $a && length $a && !$ids->($to)->{$a}) { print "no heading: $f -> $l#$a\n"; $bad++ }
    }
}
print scalar(@map), " pages, $bad problems\n"; exit($bad ? 1 : 0);
