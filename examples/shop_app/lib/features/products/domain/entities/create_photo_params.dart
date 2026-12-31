import 'package:shop_app/core/files/app_file.dart';

class CreatePhotoParams {
  const CreatePhotoParams({
    required this.id,
    required this.photo,
    this.caption,
  });

  final String id;
  final AppFile photo;
  final String? caption;
}
