import 'package:shop_app/core/live/live_feed.dart';

abstract interface class WatchChatSource {
  LiveFeed<Object> open();
}
