import 'package:dio/dio.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/network/api_endpoints.dart';
import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/orders/data/models/order_model.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';
import 'package:shop_app/core/files/progress.dart';
import 'package:shop_app/core/files/downloads.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';

class OrdersRemoteDataSource {
  const OrdersRemoteDataSource(this._dio);

  final Dio _dio;

  Future<List<OrderModel>> getOrders() async {
    final response = await _dio.get<dynamic>(ApiEndpoints.getOrders);
    ensureSuccess(response.data);
    final data = readList(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return readObjects(data, OrderModel.fromJson);
  }

  Future<OrderModel> createOrder(CreateOrderParams params) async {
    final response = await _dio.post<dynamic>(
      ApiEndpoints.createOrder,
      data: {'customer': params.customer, 'note': ?params.note},
      options: Options(extra: {Outbox.extra: true}),
    );
    ensureSuccess(response.data);
    final data = readMap(readPath(response.data, const <String>['data']));
    if (data == null) throw ApiException(serverMessage(response.data));
    return OrderModel.fromJson(data);
  }

  Future<String> downloadInvoice(
    DownloadInvoiceParams params, {
    required String folder,
    OnProgress? onProgress,
  }) async {
    var path = '';
    await _dio.download(
      ApiEndpoints.downloadInvoice(params.id),
      (headers) => path = downloadPath(folder, headers, 'invoice'),
      onReceiveProgress: onProgress,
    );
    return path;
  }
}
