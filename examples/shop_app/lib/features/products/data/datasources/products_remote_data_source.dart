import 'package:dio/dio.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/network/api_endpoints.dart';
import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/products/data/models/product_model.dart';
import 'package:shop_app/features/products/domain/entities/get_products_params.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/features/products/domain/entities/create_product_params.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';
import 'package:shop_app/features/products/domain/entities/update_product_params.dart';
import 'package:shop_app/features/products/domain/entities/delete_product_params.dart';
import 'package:shop_app/core/files/progress.dart';
import 'package:shop_app/core/files/multipart_file.dart';
import 'package:shop_app/features/products/data/models/photo_model.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';

class ProductsRemoteDataSource {
  const ProductsRemoteDataSource(this._dio);

  final Dio _dio;

  Future<List<ProductModel>> getProducts(GetProductsParams params) async {
    final response = await _dio.get<dynamic>(
      ApiEndpoints.getProducts,
      queryParameters: {
        'page': params.page,
        'limit': params.limit,
        'q': ?params.q,
        'sort': ?params.sort,
        'price_gte': ?params.priceGte,
      },
    );
    ensureSuccess(response.data);
    final data = readList(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return readObjects(data, ProductModel.fromJson);
  }

  Future<ProductModel> createProduct(CreateProductParams params) async {
    final response = await _dio.post<dynamic>(
      ApiEndpoints.createProduct,
      data: {
        'title': params.title,
        'price': params.price,
        'in_stock': params.inStock,
      },
      options: Options(extra: {Outbox.extra: true}),
    );
    ensureSuccess(response.data);
    final data = readMap(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return ProductModel.fromJson(data);
  }

  Future<ProductModel> getProduct(GetProductParams params) async {
    final response = await _dio.get<dynamic>(
      ApiEndpoints.getProduct(params.id),
    );
    ensureSuccess(response.data);
    final data = readMap(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return ProductModel.fromJson(data);
  }

  Future<ProductModel> updateProduct(UpdateProductParams params) async {
    final response = await _dio.put<dynamic>(
      ApiEndpoints.updateProduct(params.id),
      data: {
        'title': params.title,
        'price': params.price,
        'in_stock': params.inStock,
      },
      options: Options(extra: {Outbox.extra: true}),
    );
    ensureSuccess(response.data);
    final data = readMap(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return ProductModel.fromJson(data);
  }

  Future<void> deleteProduct(DeleteProductParams params) async {
    final response = await _dio.delete<dynamic>(
      ApiEndpoints.deleteProduct(params.id),
      options: Options(extra: {Outbox.extra: true}),
    );
    ensureSuccess(response.data);
  }

  Future<PhotoModel> createPhoto(
    CreatePhotoParams params, {
    OnProgress? onProgress,
  }) async {
    final response = await _dio.post<dynamic>(
      ApiEndpoints.createPhoto(params.id),
      data: FormData.fromMap({
        'photo': multipartFile(params.photo),
        'caption': ?params.caption,
      }),
      onSendProgress: onProgress,
    );
    ensureSuccess(response.data);
    final data = readMap(response.data);
    if (data == null) throw ApiException(serverMessage(response.data));
    return PhotoModel.fromJson(data);
  }
}
