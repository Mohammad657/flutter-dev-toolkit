import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/core/files/progress.dart';

abstract interface class OrdersRepository {
  Future<Result<List<Order>>> getOrders();
  Future<Result<Order>> createOrder(CreateOrderParams params);
  Future<Result<String>> downloadInvoice(
    DownloadInvoiceParams params, {
    required String folder,
    OnProgress? onProgress,
  });
}
