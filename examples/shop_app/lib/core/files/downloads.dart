import 'dart:io';

import 'package:dio/dio.dart';
import 'package:path_provider/path_provider.dart';

/// The folder of this app for downloads.
Future<String> downloadsFolder() async {
  final documents = await getApplicationDocumentsDirectory();
  final folder = Directory('${documents.path}/downloads');
  await folder.create(recursive: true);
  return folder.path;
}

/// A free path for the file, with the name that the server gives.
String downloadPath(String folder, Headers headers, String otherwise) {
  final given = RegExp(r'filename="?([^";]+)"?')
      .firstMatch(headers.value('content-disposition') ?? '')
      ?.group(1);
  // The server must not choose another folder.
  final clean = (given ?? otherwise)
      .split(RegExp(r'[/\\]'))
      .last
      .replaceAll(RegExp(r'[<>:"|?*\x00-\x1F]'), '_');
  final name = clean.replaceAll('.', '').trim().isEmpty ? otherwise : clean;
  final dot = name.lastIndexOf('.');
  final start = dot > 0 ? name.substring(0, dot) : name;
  final end = dot > 0 ? name.substring(dot) : '';
  var path = '$folder/$name';
  for (var i = 2; File(path).existsSync(); i++) {
    path = '$folder/$start ($i)$end';
  }
  return path;
}
