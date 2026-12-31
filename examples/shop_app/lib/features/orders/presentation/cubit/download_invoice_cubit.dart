import 'package:flutter/foundation.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/files/downloads.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/features/orders/domain/usecases/download_invoice.dart';

class DownloadInvoiceCubit extends Cubit<RequestState<String>> {
  DownloadInvoiceCubit(this._downloadInvoice) : super(const RequestInitial());

  final DownloadInvoice _downloadInvoice;

  /// From 0 to 1 while the file is on its way. Null when nobody knows.
  final progress = ValueNotifier<double?>(null);

  void _onProgress(int done, int total) {
    if (!isClosed) progress.value = total > 0 ? done / total : null;
  }

  @override
  Future<void> close() {
    progress.dispose();
    return super.close();
  }

  Future<void> submit(DownloadInvoiceParams params) async {
    if (state is RequestLoading<String>) return;
    progress.value = null;
    emit(const RequestLoading());
    final folder = await downloadsFolder();
    if (isClosed) return;
    final result = await _downloadInvoice(
      params,
      folder: folder,
      onProgress: _onProgress,
    );
    if (isClosed) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
