/// A file that the user chose. It is read only when it is sent.
class AppFile {
  const AppFile({required this.name, required this.length, required this.open});

  factory AppFile.bytes(String name, List<int> bytes) => AppFile(
    name: name,
    length: bytes.length,
    open: () => Stream.value(bytes),
  );

  final String name;
  final int length;
  final Stream<List<int>> Function() open;
}
