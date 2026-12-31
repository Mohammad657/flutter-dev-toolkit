import 'package:shop_app/features/products/data/datasources/products_remote_data_source.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';
import 'package:shop_app/core/error/guard.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_products_params.dart';
import 'package:shop_app/features/products/domain/entities/create_product_params.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';
import 'package:shop_app/features/products/domain/entities/update_product_params.dart';
import 'package:shop_app/features/products/domain/entities/delete_product_params.dart';
import 'package:shop_app/features/products/domain/entities/photo.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';
import 'package:shop_app/core/files/progress.dart';

class ProductsRepositoryImpl implements ProductsRepository {
  const ProductsRepositoryImpl(this._remote);

  final ProductsRemoteDataSource _remote;

  @override
  Future<Result<List<Product>>> getProducts(GetProductsParams params) =>
      guard(() => _remote.getProducts(params));

  @override
  Future<Result<Product>> createProduct(CreateProductParams params) =>
      guard(() => _remote.createProduct(params));

  @override
  Future<Result<Product>> getProduct(GetProductParams params) =>
      guard(() => _remote.getProduct(params));

  @override
  Future<Result<Product>> updateProduct(UpdateProductParams params) =>
      guard(() => _remote.updateProduct(params));

  @override
  Future<Result<void>> deleteProduct(DeleteProductParams params) =>
      guard(() => _remote.deleteProduct(params));

  @override
  Future<Result<Photo>> createPhoto(
    CreatePhotoParams params, {
    OnProgress? onProgress,
  }) => guard(() => _remote.createPhoto(params, onProgress: onProgress));
}
