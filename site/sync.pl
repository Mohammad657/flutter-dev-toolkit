#!/usr/bin/perl
# Writes the help text of every program into the guides, so that nobody has to copy it. Run it after a change to a command.
# Usage: perl site/sync.pl <folder with the programs> [--check]     --check changes nothing and ends with 1 when a text is old
# The folder is the installed toolkit, or artifacts/bin after test-net.ps1.
use strict; use warnings; use utf8; use FindBin; binmode STDOUT, ':encoding(UTF-8)';
my ($folder, $check) = @ARGV; die "Usage: perl site/sync.pl <folder with the programs> [--check]\n" unless $folder && -d $folder; my $docs = "$FindBin::Bin/../docs"; my ($old, %help) = (0); $ENV{FDT_LANG} = 'en';
# authgen and authserver show their help when they get nothing to do.
sub help { my $name = shift; return $help{$name} //= do { my ($file) = grep { -f } map { ("$_/$name.exe", "$_/$name") } $folder, "$folder/$name/release"; die "$name is not in $folder\n" unless $file; my $ask = $name =~ /^auth/ ? '' : ' --help'; open my $p, '-|:encoding(UTF-8)', qq("$file"$ask) or die "$file: $!\n"; local $/; my $t = <$p>; close $p; $t =~ s/\r//g; $t =~ s/\s+$//; die "$name gave no help\n" if length $t < 100; $t } }
for my $f ("$docs/cli.md", "$docs/ar/cli.md") {
    open my $h, '<:encoding(UTF-8)', $f or die "$f: $!\n"; local $/; my $t = <$h>; close $h; $t =~ s/\r//g; my $new = $t =~ s{(<!-- help: (\w+) -->\n```text\n).*?(```\n<!-- /help -->)}{my ($a, $n, $z) = ($1, $2, $3); $a . help($n) . "\n$z"}gser;
    next if $new eq $t; $old++; print(($check ? 'old: ' : 'written: ') . "$f\n"); next if $check; open $h, '>:raw:encoding(UTF-8)', $f or die "$f: $!\n"; print $h $new; close $h;
}
print "The help texts are " . ($old && $check ? "old. Run this without --check.\n" : "up to date.\n"); exit($old && $check ? 1 : 0);
