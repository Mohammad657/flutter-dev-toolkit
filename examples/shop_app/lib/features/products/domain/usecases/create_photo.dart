import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/photo.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';
import 'package:shop_app/core/files/progress.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';

class CreatePhoto {
  const CreatePhoto(this._repository);

  final ProductsRepository _repository;

  Future<Result<Photo>> call(
    CreatePhotoParams params, {
    OnProgress? onProgress,
  }) => _repository.createPhoto(params, onProgress: onProgress);
}
