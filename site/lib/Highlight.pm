package Highlight;
# Colours for code. One pattern for each language, tried from left to right.
use strict; use warnings; use utf8; use Exporter 'import';
our @EXPORT_OK = qw(highlight esc);

sub esc { my $t = shift; $t =~ s/&/&amp;/g; $t =~ s/</&lt;/g; $t =~ s/>/&gt;/g; $t =~ s/"/&quot;/g; $t }

my $double = qr/"(?:[^"\\\n]|\\.)*"/; my $single = qr/'(?:[^'\\\n]|\\.)*'/; my $number = qr/(?<![\w.])-?\d+(?:\.\d+)?(?![\w.])/;
my $dart = join '|', qw(import export part library class abstract final sealed extends implements with mixin enum const var late factory super this return async await if else for in while throw rethrow try catch on switch case default void required is as null true false new get set static typedef override);
my $kotlin = join '|', qw(plugins android id version apply false true val var fun class object return if else defaultConfig);
# c comment, k key or property, s string, n number, w word of the language, o option, v variable, t type
my %rules = (
    dart => [[c => qr{//[^\n]*}], [s => qr/r?(?:$single|$double)/], [v => qr/\@\w+/], [w => qr/\b(?:$dart)\b/], [t => qr/\b[A-Z]\w*\b/], [n => $number]],
    kotlin => [[c => qr{//[^\n]*}], [s => $double], [w => qr/\b(?:$kotlin)\b/], [n => $number]],
    json => [[c => qr{//[^\n]*}], [k => qr/$double(?=\s*:)/], [s => $double], [w => qr/\b(?:true|false|null)\b/], [n => $number]],
    yaml => [[c => qr/(?:(?<=\s)|^)#[^\n]*/m], [s => qr/$double|$single/], [k => qr/[\w.\/\$<>{}-]+(?=:(?:\s|$))/m], [w => qr/\b(?:true|false|null)\b/], [n => $number]],
    powershell => [[c => qr/(?:(?<=\s)|^)#[^\n]*/m], [s => qr/$double|$single/], [v => qr/\$[\w:]+/], [w => qr/^(?!\s)[\w.\\\/-]+/m], [o => qr/(?<=\s)--?[A-Za-z][\w-]*/]],
    http => [[w => qr/^(?:GET|POST|PUT|PATCH|DELETE|HTTP\/[\d.]+)\b/m], [k => qr/^[\w-]+(?=:)/m], [s => $double], [n => $number]],
    diff => [[c => qr/^(?:---|\+\+\+|@@)[^\n]*/m], [ins => qr/^\+[^\n]*/m], [del => qr/^-[^\n]*/m]],
);
$rules{bash} = $rules{sh} = $rules{powershell}; $rules{dockerfile} = [[c => qr/^#[^\n]*/m], [w => qr/^[A-Z]+\b/m], [s => $double]];

sub highlight {
    my ($language, $code) = @_; my $rules = $rules{$language // ''} or return esc($code); my $out = ''; pos($code) = 0;
    PLACE: while (pos($code) < length $code) {
        for my $r (@$rules) { next unless $code =~ /\G($r->[1])/gc && length $1; $out .= qq(<span class="$r->[0]">) . esc($1) . '</span>'; next PLACE }
        $code =~ /\G(\w+|.)/gcs; $out .= esc($1);
    }
    return $out;
}
1;
