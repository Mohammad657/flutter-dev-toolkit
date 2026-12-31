sealed class Failure {
  const Failure({this.message});

  /// Text from the server that can be shown to the user, if there is any.
  final String? message;
}

final class NetworkFailure extends Failure {
  const NetworkFailure();
}

/// Not an error: the change is on the device and will be sent later.
final class KeptOffline extends Failure {
  const KeptOffline();
}

final class UnauthorizedFailure extends Failure {
  const UnauthorizedFailure({super.message});
}

final class ServerFailure extends Failure {
  const ServerFailure({super.message, this.statusCode});

  final int? statusCode;
}
