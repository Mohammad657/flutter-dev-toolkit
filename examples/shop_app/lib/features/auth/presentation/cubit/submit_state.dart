import 'package:shop_app/core/error/failure.dart';

sealed class SubmitState {
  const SubmitState();
}

final class SubmitIdle extends SubmitState {
  const SubmitIdle();
}

final class SubmitInProgress extends SubmitState {
  const SubmitInProgress();
}

final class SubmitSuccess extends SubmitState {
  const SubmitSuccess();
}

final class SubmitFailure extends SubmitState {
  const SubmitFailure(this.failure);

  final Failure failure;
}
