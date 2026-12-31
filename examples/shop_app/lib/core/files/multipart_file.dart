import 'package:dio/dio.dart';
import 'package:shop_app/core/files/app_file.dart';

/// Reads the file again when the request is repeated after a token refresh.
MultipartFile multipartFile(AppFile file) =>
    MultipartFile.fromStream(file.open, file.length, filename: file.name);
