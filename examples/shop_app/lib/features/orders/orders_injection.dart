import 'package:get_it/get_it.dart';
import 'package:shop_app/features/orders/data/datasources/orders_remote_data_source.dart';
import 'package:shop_app/features/orders/data/repositories/orders_repository_impl.dart';
import 'package:shop_app/features/orders/domain/repositories/orders_repository.dart';
import 'package:shop_app/features/orders/domain/usecases/get_orders.dart';
import 'package:shop_app/features/orders/presentation/cubit/get_orders_cubit.dart';
import 'package:shop_app/features/orders/domain/usecases/create_order.dart';
import 'package:shop_app/features/orders/presentation/cubit/create_order_cubit.dart';
import 'package:shop_app/features/orders/domain/usecases/download_invoice.dart';
import 'package:shop_app/features/orders/presentation/cubit/download_invoice_cubit.dart';
import 'package:shop_app/features/orders/domain/repositories/watch_order_events_source.dart';
import 'package:shop_app/features/orders/data/datasources/watch_order_events_live_source.dart';
import 'package:shop_app/features/orders/presentation/cubit/watch_order_events_cubit.dart';

void registerOrders(GetIt getIt) {
  getIt
    ..registerLazySingleton<OrdersRemoteDataSource>(
      () => OrdersRemoteDataSource(getIt()),
    )
    ..registerLazySingleton<OrdersRepository>(
      () => OrdersRepositoryImpl(getIt()),
    )
    ..registerLazySingleton<GetOrders>(() => GetOrders(getIt()))
    ..registerFactory<GetOrdersCubit>(() => GetOrdersCubit(getIt()));
  getIt
    ..registerLazySingleton<CreateOrder>(() => CreateOrder(getIt()))
    ..registerFactory<CreateOrderCubit>(() => CreateOrderCubit(getIt()));
  getIt
    ..registerLazySingleton<DownloadInvoice>(() => DownloadInvoice(getIt()))
    ..registerFactory<DownloadInvoiceCubit>(
      () => DownloadInvoiceCubit(getIt()),
    );
  getIt
    ..registerLazySingleton<WatchOrderEventsSource>(
      () => WatchOrderEventsLiveSource(getIt()),
    )
    ..registerFactory<WatchOrderEventsCubit>(
      () => WatchOrderEventsCubit(getIt()),
    );
}
