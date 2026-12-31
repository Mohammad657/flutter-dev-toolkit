import 'package:shop_app/core/error/failure.dart';

/// The state of one request, for the cubits of all features.
sealed class RequestState<T> {
  const RequestState();
}

final class RequestInitial<T> extends RequestState<T> {
  const RequestInitial();
}

final class RequestLoading<T> extends RequestState<T> {
  const RequestLoading();
}

final class RequestSuccess<T> extends RequestState<T> {
  const RequestSuccess(this.data);

  final T data;
}

final class RequestFailure<T> extends RequestState<T> {
  const RequestFailure(this.failure);

  final Failure failure;
}
