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

abstract interface class ProductsRepository {
  Future<Result<List<Product>>> getProducts(GetProductsParams params);
  Future<Result<Product>> createProduct(CreateProductParams params);
  Future<Result<Product>> getProduct(GetProductParams params);
  Future<Result<Product>> updateProduct(UpdateProductParams params);
  Future<Result<void>> deleteProduct(DeleteProductParams params);
  Future<Result<Photo>> createPhoto(
    CreatePhotoParams params, {
    OnProgress? onProgress,
  });
}
