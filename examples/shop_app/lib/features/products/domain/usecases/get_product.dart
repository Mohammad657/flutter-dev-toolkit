import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';

class GetProduct {
  const GetProduct(this._repository);

  final ProductsRepository _repository;

  Future<Result<Product>> call(GetProductParams params) =>
      _repository.getProduct(params);
}
