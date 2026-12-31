import 'package:flutter/foundation.dart';
import 'package:shop_app/core/error/failure.dart';

enum LiveStatus { connecting, open, waiting, ended }

class LiveMessage<T> {
  const LiveMessage(this.event, this.data);

  final String event;
  final T data;
}

/// A connection that stays open. It connects again by itself.
abstract interface class LiveFeed<T> {
  /// Ends with a [Failure] when connecting again would not help.
  Stream<LiveMessage<T>> get messages;
  ValueListenable<LiveStatus> get status;

  /// False when there is no connection now, or when it only receives.
  bool send(Object data);
  Future<void> close();
}

/// What a page shows of a [LiveFeed].
class LiveState<T> {
  const LiveState({
    this.messages = const [],
    this.status = LiveStatus.connecting,
    this.failure,
  });

  /// The newest first.
  final List<LiveMessage<T>> messages;
  final LiveStatus status;
  final Failure? failure;

  LiveState<T> withMessage(LiveMessage<T> message) => LiveState(
    // Old messages must not fill the memory.
    messages: [message, ...messages.take(199)],
    status: status,
  );

  LiveState<T> withStatus(LiveStatus status) =>
      LiveState(messages: messages, status: status, failure: failure);

  LiveState<T> withFailure(Failure failure) =>
      LiveState(messages: messages, status: LiveStatus.ended, failure: failure);
}
