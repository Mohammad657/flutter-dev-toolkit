import 'package:flutter/foundation.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/photo.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';
import 'package:shop_app/features/products/domain/usecases/create_photo.dart';

class CreatePhotoCubit extends Cubit<RequestState<Photo>> {
  CreatePhotoCubit(this._createPhoto) : super(const RequestInitial());

  final CreatePhoto _createPhoto;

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

  Future<void> submit(CreatePhotoParams params) async {
    if (state is RequestLoading<Photo>) return;
    progress.value = null;
    emit(const RequestLoading());
    final result = await _createPhoto(params, onProgress: _onProgress);
    if (isClosed) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
