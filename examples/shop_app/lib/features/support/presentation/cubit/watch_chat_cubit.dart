import 'dart:async';

import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/live/live_feed.dart';

import 'package:shop_app/features/support/domain/repositories/watch_chat_source.dart';

class WatchChatCubit extends Cubit<LiveState<Object>> {
  WatchChatCubit(this._source) : super(const LiveState());

  final WatchChatSource _source;
  LiveFeed<Object>? _feed;

  /// Opens the connection, and again after a failure.
  Future<void> load() async {
    await _feed?.close();
    if (isClosed) return;
    final feed = _feed = _source.open();
    emit(LiveState(messages: state.messages));
    feed.status.addListener(() => emit(state.withStatus(feed.status.value)));
    feed.messages.listen(
      (message) => emit(state.withMessage(message)),
      onError: (Object e) =>
          emit(state.withFailure(e is Failure ? e : const NetworkFailure())),
    );
  }

  bool send(String text) => _feed?.send(text) ?? false;

  @override
  Future<void> close() async {
    await _feed?.close();
    return super.close();
  }
}
