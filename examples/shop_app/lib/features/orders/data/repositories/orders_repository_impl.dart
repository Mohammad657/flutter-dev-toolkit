import 'package:shop_app/features/orders/data/datasources/orders_remote_data_source.dart';
import 'package:shop_app/features/orders/domain/repositories/orders_repository.dart';
import 'package:shop_app/core/error/guard.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/core/files/progress.dart';

class OrdersRepositoryImpl implements OrdersRepository {
  const OrdersRepositoryImpl(this._remote);

  final OrdersRemoteDataSource _remote;

  @override
  Future<Result<List<Order>>> getOrders() => guard(() => _remote.getOrders());

  @override
  Future<Result<Order>> createOrder(CreateOrderParams params) =>
      guard(() => _remote.createOrder(params));

  @override
  Future<Result<String>> downloadInvoice(
    DownloadInvoiceParams params, {
    required String folder,
    OnProgress? onProgress,
  }) => guard(
    () =>
        _remote.downloadInvoice(params, folder: folder, onProgress: onProgress),
  );
}
