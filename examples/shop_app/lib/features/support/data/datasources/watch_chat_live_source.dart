import 'package:shop_app/core/live/live_client.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/core/network/api_endpoints.dart';

import 'package:shop_app/features/support/domain/repositories/watch_chat_source.dart';

class WatchChatLiveSource implements WatchChatSource {
  const WatchChatLiveSource(this._client);

  final LiveClient _client;

  @override
  LiveFeed<Object> open() =>
      _client.open(ApiEndpoints.watchChat, read: (data) => data, socket: true);
}
