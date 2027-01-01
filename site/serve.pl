#!/usr/bin/perl
# Shows _site at http://localhost:8080/flutter-dev-toolkit/, with the same folders as on GitHub Pages. For looking only.
use strict; use warnings; use IO::Socket::INET; use FindBin; use IO::Compress::Gzip qw(gzip);
my $port = shift || 8080; my $out = "$FindBin::Bin/../_site"; my $base = do { open my $h, '<', "$FindBin::Bin/brand.txt" or die $!; local $/; '/' . (<$h> =~ m{^Repository=[^/\s]+/(\S+)}m)[0] . '/' };
my %type = (html => 'text/html; charset=utf-8', css => 'text/css; charset=utf-8', js => 'text/javascript; charset=utf-8', json => 'application/json; charset=utf-8', svg => 'image/svg+xml', png => 'image/png', webp => 'image/webp', woff2 => 'font/woff2', xml => 'application/xml', txt => 'text/plain; charset=utf-8');
my $server = IO::Socket::INET->new(LocalAddr => '127.0.0.1', LocalPort => $port, Listen => 50, ReuseAddr => 1) or die "port $port: $!\n"; $| = 1; print "http://localhost:$port$base\n";
while (my $c = $server->accept) {
    my $line = <$c>; next unless $line; my $zip = 0; while (my $h = <$c>) { last if $h =~ /^\r?\n$/; $zip = 1 if $h =~ /^accept-encoding:.*gzip/i } my ($path) = $line =~ m{^\w+ ([^ ?]+)}; $path = '' unless defined $path; $path =~ s/%([0-9A-Fa-f]{2})/chr hex $1/ge;
    if ($path eq '/' || "$path/" eq $base) { print $c "HTTP/1.1 302 Found\r\nLocation: $base\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"; close $c; next }
    my $file = $path =~ m{^\Q$base\E(.*)} && $path !~ /\.\./ ? "$out/$1" : ''; $file .= 'index.html' if $file =~ m{/$}; my $status = '200 OK'; if (!-f $file) { $status = '404 Not Found'; $file = "$out/404.html" }
    open my $f, '<:raw', $file or next; local $/; my $body = <$f>; my ($end) = $file =~ /\.(\w+)$/; if ($zip && $end =~ /^(html|css|js|json|svg|xml|txt)$/) { gzip(\$body => \my $small); $body = $small } else { $zip = 0 }
    binmode $c; print $c "HTTP/1.1 $status\r\nContent-Type: " . ($type{$end} || 'application/octet-stream') . ($zip ? "\r\nContent-Encoding: gzip" : "") . "\r\nCache-Control: no-store\r\nContent-Length: " . length($body) . "\r\nConnection: close\r\n\r\n$body"; close $c;
}
