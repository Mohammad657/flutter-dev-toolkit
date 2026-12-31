import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/core/files/progress.dart';
import 'package:shop_app/features/orders/domain/repositories/orders_repository.dart';

class DownloadInvoice {
  const DownloadInvoice(this._repository);

  final OrdersRepository _repository;

  Future<Result<String>> call(
    DownloadInvoiceParams params, {
    required String folder,
    OnProgress? onProgress,
  }) => _repository.downloadInvoice(
    params,
    folder: folder,
    onProgress: onProgress,
  );
}
