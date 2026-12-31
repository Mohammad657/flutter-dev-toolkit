import 'dart:async';

import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/features/orders/domain/entities/order_event.dart';
import 'package:shop_app/features/orders/domain/repositories/watch_order_events_source.dart';

class WatchOrderEventsCubit extends Cubit<LiveState<OrderEvent>> {
  WatchOrderEventsCubit(this._source) : super(const LiveState());

  final WatchOrderEventsSource _source;
  LiveFeed<OrderEvent>? _feed;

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
