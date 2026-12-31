import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_products_params.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';

class GetProducts {
  const GetProducts(this._repository);

  final ProductsRepository _repository;

  Future<Result<List<Product>>> call(GetProductsParams params) =>
      _repository.getProducts(params);
}
