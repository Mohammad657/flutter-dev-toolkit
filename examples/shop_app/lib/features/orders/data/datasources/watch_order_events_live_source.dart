import 'package:shop_app/core/live/live_client.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/core/network/api_endpoints.dart';
import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/orders/data/models/order_event_model.dart';
import 'package:shop_app/features/orders/domain/entities/order_event.dart';
import 'package:shop_app/features/orders/domain/repositories/watch_order_events_source.dart';

class WatchOrderEventsLiveSource implements WatchOrderEventsSource {
  const WatchOrderEventsLiveSource(this._client);

  final LiveClient _client;

  @override
  LiveFeed<OrderEvent> open() => _client.open(
    ApiEndpoints.watchOrderEvents,
    read: (data) {
      final json = readMap(data);
      return json == null ? null : OrderEventModel.fromJson(json);
    },
  );
}
