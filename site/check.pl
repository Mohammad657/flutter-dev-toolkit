#!/usr/bin/perl
# Finds what is out of date in the guides. The code is right, and the text has to follow it. Needs only Perl.
# Usage: perl site/check.pl [--online]     --online also asks GitHub for the files of the newest release
use strict; use warnings; use utf8; use FindBin; use File::Basename; binmode STDOUT, ':encoding(UTF-8)';
my $repo = dirname($FindBin::Bin); my $online = grep { $_ eq '--online' } @ARGV; my ($bad, $done) = (0, 0);
sub slurp { my $f = "$repo/$_[0]"; open my $h, '<:encoding(UTF-8)', $f or die "$f: $!\n"; local $/; my $t = <$h>; $t =~ s/\r//g; $t =~ s/^\x{FEFF}//; $t }
sub wrong { print "FAIL  $_[0]\n"; $bad++ } sub check { my ($ok, $what) = @_; $done++; wrong($what) unless $ok }

# ---- Every key of a configuration file, with its default ----
# [class, source file, guide, heading that its tables are under (empty: until the next class)]
my @classes = (['GenConfig', 'flutter_auth_gen/src/Engine.cs', 'generator-options', 'Project options', 'Feature options'], ['FeatureConfig', 'flutter_auth_gen/src/Features.cs', 'generator-options', 'Feature options', 'Related'],
    ['ServerConfig', 'flutter_auth_gen/src/AuthServer.cs', 'server-options', 'One server', 'A project file'], ['CustomApi', 'flutter_auth_gen/src/CustomApi.cs', 'server-options', 'An endpoint', 'Data'],
    ['Collection', 'flutter_auth_gen/src/Records.cs', 'server-options', 'Data', 'A live connection'], ['LiveRoute', 'flutter_auth_gen/src/Live.cs', 'server-options', 'A live connection', 'A step of a scenario'], ['ScenarioStep', 'flutter_auth_gen/src/Scenario.cs', 'server-options', 'A step of a scenario', 'Related']);
for (@classes) {
    my ($class, $source, $guide, $from, $to) = @$_; my ($code) = slurp($source) =~ /^    public class $class\b.*?\n    \{\n(.*?)\n    \}/ms or do { wrong("$source has no class $class"); next }; my %key;
    for my $l (split /\n/, $code) { $key{$2} = $3 if $l =~ /^        public (string|int|bool|double|List<[^=;]+>|Dictionary<[^=;]+>) (\w+)(?: = ([^;]+))?;/ }
    check(keys %key > 4, "$class: the keys were not found in $source"); my ($part) = slurp("docs/$guide.md") =~ /^## $from\n(.*?)^## $to$/ms or do { wrong("docs/$guide.md: no part from \"$from\" to \"$to\""); next };
    my %row; for (split /\n/, $part) { $row{$1} = $2 while /^\| `(\w+)` \| ([^|]*?) ?\| /g } my $arabic = slurp("docs/ar/$guide.md");
    for my $k (sort keys %key) {
        check(exists $row{$k}, "docs/$guide.md: `$k` of $class is not documented"); check($arabic =~ /\| `$k` \|/, "docs/ar/$guide.md: `$k` of $class is not documented"); next unless exists $row{$k};
        # Lists and empty texts have no default that a reader needs.
        my $real = $key{$k} // ''; $real =~ s/^"(.*)"$/$1/; next if $real eq '' || $real =~ /^new /; $real = 'false' if $real eq ''; my ($said) = $row{$k} =~ /`([^`]*)`/; check(defined $said && $said eq $real, "docs/$guide.md: the default of `$k` is `$real`, not " . ($row{$k} || 'empty'));
    }
    for my $k (sort keys %row) { check(exists $key{$k} || $k eq 'Kind', "docs/$guide.md: `$k` is not a key of $class") }
}

# ---- Every command and option of the help texts ----
my $cli = slurp('docs/cli.md'); my %help; $help{$1} = $2 while $cli =~ /<!-- help: (\w+) -->\n```text\n(.*?)```/gs; check(keys %help == 7, 'docs/cli.md: a help text is missing');
my %programs = (authgen => 'flutter_auth_gen/src/Cli.cs', authserver => 'flutter_auth_gen/src/ServersCli.cs', map { $_ => "cli/$_/Program.cs" } qw(androidsdk apicontract flutterenv projectdoctor workspace));
for my $p (sort keys %help) {
    my ($table) = $cli =~ /^## `$p`\n(.*?)<details>/ms; my $guides = join '', map { slurp("docs/$_.md") } qw(workspace auth-generator add-features auth-test-servers test-server-data api-contracts project-doctor environment-manager android-sdk-manager);
    for my $o (do { my %s; grep { !$s{$_}++ } $help{$p} =~ /(?<![\w-])(--[a-z][a-z-]+)/g }) { next if $o eq '--help'; check(("$table$guides" =~ /\Q$o\E(?![\w-])/), "docs/cli.md: $p $o is not explained") }
    if ($p ne 'authserver') { for my $c (do { my %s; grep { !$s{$_}++ } $help{$p} =~ /^ *(?:Usage: )?$p ([a-z][a-z-]+)\b/gm }) { check($table =~ /`(?:$p )?\Q$c\E\b/, "docs/cli.md: the command $p $c is not in the table") } }
    # A help text that was changed in the code, but not here
    my $code = slurp($programs{$p}); if ($code =~ /const string Help = """\n(.*?)\n\s*""";/s) { my $text = $1; $text =~ s/^ {8}//mg; (my $here = $help{$p}) =~ s/\s+$//; check($text eq $here, "docs/cli.md: the help of $p is old. Run perl site/sync.pl") }
}
my %arabic_help; my $cli_ar = slurp('docs/ar/cli.md'); $arabic_help{$1} = $2 while $cli_ar =~ /<!-- help: (\w+) -->\n```text\n(.*?)```/gs; for (sort keys %help) { check(($arabic_help{$_} // '') eq $help{$_}, "docs/ar/cli.md: the help of $_ is different from the English page") }

# ---- Scenarios, kinds and examples ----
my $scenario = slurp('flutter_auth_gen/src/Scenario.cs'); for my $s ($scenario =~ /new ScenarioPreset \{ Id = "(\w+)"/g) { for my $f ('docs/auth-test-servers.md', 'docs/ar/auth-test-servers.md', 'site/demos.js') { check(slurp($f) =~ /\b$s\b/, "$f: the scenario $s is missing") } }
my $server = slurp('flutter_auth_gen/src/AuthServer.cs'); while ($server =~ /new AuthKind \{ Id = "(\w+)".*?Port = (\d+)/gs) { my ($k, $port) = ($1, $2); for my $f ('docs/auth-test-servers.md', 'docs/ar/auth-test-servers.md') { check(slurp($f) =~ /^\| `$k` \| $port \|/m, "$f: $k with port $port is missing") } }

# ---- Both languages have the same pages, headings, code, tables and pictures ----
my @pages; for (split /\n/, slurp('site/nav.txt')) { next if /^#|^\[|^\s*$/; my ($name, @rest) = split /\s*\|\s*/; my ($file) = map { /^<(.+)/ ? $1 : () } @rest; push @pages, [$name, $file // "docs/$name.md"] }
my %known = map { ("docs/$_->[0].md" => 1, "docs/ar/$_->[0].md" => 1, $_->[1] => 1) } @pages;
for my $f (glob("$repo/docs/*.md $repo/docs/*/*.md $repo/docs/*/*/*.md")) { (my $short = $f) =~ s{^\Q$repo\E/}{}; next if $short =~ m{^docs/plan/}; check($known{$short}, "$short is not in site/nav.txt, so nobody finds it") }
sub shape {
    my $t = shift; my %s; my @code; $t =~ s/^( *)```(\w*)[^\n]*\n(.*?)^ *```$/push @code, [$2, $3]; "\@code"/gmse; $s{code} = [map { $_->[0] eq 'mermaid' ? 'mermaid' : $_->[1] =~ s{^ +}{}mgr } @code];
    $s{headings} = join ' ', map { length } $t =~ /^(#+) /mg; $s{'table rows'} = () = $t =~ /^\|/mg; $s{pictures} = join ' ', $t =~ m{images/(?:ar/)?([\w-]+)-light}g; $s{demos} = join ' ', $t =~ /<!-- demo: (\w+)/g; $s{notes} = join ' ', $t =~ /^> \[!(\w+)\]/mg; return \%s;
}
for (@pages) {
    my ($name, $file) = @$_; my $ar = "docs/ar/$name.md"; if (!-f "$repo/$ar") { wrong("$ar: the translation is missing"); next } my ($a, $b) = (slurp($file), slurp($ar)); my ($x, $y) = (shape($a), shape($b));
    for my $k ('headings', 'table rows', 'pictures', 'demos', 'notes') { check($x->{$k} eq $y->{$k}, "$ar: other $k than in $file ($x->{$k} / $y->{$k})") }
    check(@{ $x->{code} } == @{ $y->{code} }, "$ar: " . @{ $y->{code} } . " code blocks, and $file has " . @{ $x->{code} }); for my $i (0 .. $#{ $x->{code} }) { check($x->{code}[$i] eq ($y->{code}[$i] // ''), "$ar: code block " . ($i + 1) . " is different from $file") }
    check($b =~ /^<div dir="rtl">\n/ && $b =~ m{</div>\s*$}, "$ar: it must be inside <div dir=\"rtl\">, or GitHub shows it from the left");
}
{ my ($x, $y) = (shape(slurp('README.md')), shape(slurp('README.ar.md'))); check($x->{$_} eq $y->{$_}, "README.ar.md: other $_ than in README.md ($x->{$_} / $y->{$_})") for 'headings', 'table rows', 'pictures'; }

# ---- Markdown ----
for my $f ('README.md', 'README.ar.md', 'CONTRIBUTING.md', 'CHANGELOG.md', 'SECURITY.md', 'SUPPORT.md', 'CODE_OF_CONDUCT.md', map { ($_->[1], "docs/ar/$_->[0].md") } @pages) {
    my $t = slurp($f); my $fences = () = $t =~ /^ *```/mg; check($fences % 2 == 0, "$f: a code block is not closed"); (my $text = $t) =~ s/^ *```.*?^ *```$//gms; my $tops = () = $text =~ /^# /mg; check($tops == 1 || $f =~ /^README/, "$f: it has $tops main headings, not one");
    my $level = 1; for ($text =~ /^(#+) /mg) { check(length($_) <= $level + 1, "$f: a heading skips a level"); $level = length } check($text !~ /\b(?:TODO|FIXME|TBD|lorem ipsum)\b/i, "$f: unfinished text"); check($text !~ /!\[\]\(|alt=""(?! width="\d\d")/, "$f: a picture without a description");
    while ($text =~ /(?:\]\(|(?:src|srcset|href)=")(?!https?:|#|mailto:)([^)"#\s]+)/g) { my $to = $1; my $dir = dirname($f); my $full = $dir eq '.' ? $to : "$dir/$to"; 1 while $full =~ s{[^/]+/\.\./}{}; check(-e "$repo/$full", "$f: there is no $to") }
}

# ---- Version and names of the files ----
my ($version) = slurp('installer/setup.txt') =~ /^Version=(.+)$/m; for my $f ('CHANGELOG.md', 'docs/ar/changelog.md') { my ($first) = slurp($f) =~ /^## (\d\S*)/m; check($first eq $version, "$f: the newest version is $first, and the installer has $version") } check(slurp('RELEASE.md') =~ /\Qv$version\E/, "RELEASE.md: it does not name v$version");
my @files = map { "FlutterDevToolkit-$_" } slurp('.github/workflows/build.yml') =~ /\(Setup\\\.exe\|linux-x64\\\.deb\|macos-arm64\\\.pkg\)/ ? qw(Setup.exe linux-x64.deb macos-arm64.pkg) : (); check(@files == 3, 'The names of the installers in build.yml have changed. Correct them in site/check.pl and in the guides');
for my $f ('README.md', 'README.ar.md', 'docs/downloads.md', 'docs/ar/downloads.md', 'docs/installation.md', 'docs/ar/installation.md', 'site/home.html', 'site/demos.js') { my $t = slurp($f); check($t =~ /\Q$_\E/, "$f: $_ is missing") for @files; while ($t =~ /(FlutterDevToolkit-[\w-]+\.\w+)/g) { my $n = $1; check((grep { $_ eq $n } @files), "$f: $n is not a file of the release") } }
if ($online) { for my $n (@files, 'SHA256SUMS.txt') { my $code = `curl -sIL -o /dev/null -w "%{http_code}" "https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/$n"`; check($code eq '200', "The newest release gives $code for $n") } }

print "$done checks, $bad problems\n"; exit($bad ? 1 : 0);
