# Only for the search on macOS: writes which signals the group of programs gets.
$| = 1; open(my $o, '>>', $ARGV[0]); select((select($o), $| = 1)[0]);
for my $s (qw(HUP INT QUIT TERM CONT USR1 USR2 PIPE ALRM TSTP TTIN TTOU)) { $SIG{$s} = sub { my @t = localtime; printf $o "%02d:%02d:%02d SIGNAL %s\n", @t[2,1,0], $s; }; }
for (1..200) { select(undef, undef, undef, 0.3); }
