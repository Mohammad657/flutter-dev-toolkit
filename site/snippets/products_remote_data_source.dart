import 'package:dio/dio.dart';
import 'package:my_shop/core/error/error_mapper.dart';
import 'package:my_shop/core/network/api_endpoints.dart';
import 'package:my_shop/core/utils/json_reader.dart';
import 'package:my_shop/features/products/data/models/product_model.dart';
import 'package:my_shop/features/products/domain/entities/get_products_params.dart';

class ProductsRemoteDataSource {
  const ProductsRemoteDataSource(this._dio);

  final Dio _dio;

  Future<List<ProductModel>> getProducts(GetProductsParams params) async {
    final response = await _dio.get<dynamic>(
      ApiEndpoints.getProducts,
      queryParameters: {'page': params.page},
    );
    ensureSuccess(response.data);
    final data = readList(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return readObjects(data, ProductModel.fromJson);
  }
}
