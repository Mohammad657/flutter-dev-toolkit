import 'package:get_it/get_it.dart';
import 'package:shop_app/features/support/domain/repositories/watch_chat_source.dart';
import 'package:shop_app/features/support/data/datasources/watch_chat_live_source.dart';
import 'package:shop_app/features/support/presentation/cubit/watch_chat_cubit.dart';

void registerSupport(GetIt getIt) {
  getIt
    ..registerLazySingleton<WatchChatSource>(() => WatchChatLiveSource(getIt()))
    ..registerFactory<WatchChatCubit>(() => WatchChatCubit(getIt()));
}
