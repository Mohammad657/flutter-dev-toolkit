import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/features/orders/domain/entities/order_event.dart';

abstract interface class WatchOrderEventsSource {
  LiveFeed<OrderEvent> open();
}
