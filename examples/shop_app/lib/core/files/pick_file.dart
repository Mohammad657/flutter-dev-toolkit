import 'package:file_selector/file_selector.dart';
import 'package:shop_app/core/files/app_file.dart';

/// Opens the file dialog of the system. Null when the user closes it.
Future<AppFile?> pickFile() async {
  final file = await openFile();
  if (file == null) return null;
  return AppFile(
    name: file.name,
    length: await file.length(),
    open: file.openRead,
  );
}
