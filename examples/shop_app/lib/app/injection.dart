import 'package:dio/dio.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:get_it/get_it.dart';
import 'package:shop_app/core/network/dio_client.dart';
import 'package:shop_app/core/network/dio_interceptor.dart';
import 'package:shop_app/core/network/token_refresher.dart';
import 'package:shop_app/core/offline/local_store.dart';
import 'package:shop_app/core/offline/offline_interceptor.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/core/storage/secure_store.dart';
import 'package:shop_app/features/auth/data/datasources/auth_remote_data_source.dart';
import 'package:shop_app/features/auth/data/repositories/auth_repository_impl.dart';
import 'package:shop_app/features/auth/domain/repositories/auth_repository.dart';
import 'package:shop_app/features/auth/domain/usecases/sign_in.dart';
import 'package:shop_app/features/auth/domain/usecases/sign_out.dart';
import 'package:shop_app/features/auth/presentation/cubit/sign_in_cubit.dart';
import 'package:shop_app/features/products/products_injection.dart';
import 'package:shop_app/features/orders/orders_injection.dart';
import 'package:shop_app/core/live/live_client.dart';
import 'package:shop_app/features/support/support_injection.dart';

final getIt = GetIt.instance;

/// Name of the Dio instance that never sends a token. Used for the public
/// auth endpoints. Inject the unnamed [Dio] everywhere else.
const publicDio = 'publicDio';

/// Names of the two stores on the device.
const answersStore = 'answers';
const changesStore = 'changes';

void configureDependencies() {
  getIt
    // Core
    ..registerLazySingleton<SecureStore>(
      () => const FlutterSecureStore(FlutterSecureStorage()),
    )
    ..registerLazySingleton<SessionManager>(() => SessionManager(getIt()))
    ..registerLazySingleton<Dio>(() => createDio(), instanceName: publicDio)
    ..registerLazySingleton<TokenRefresher>(
      () => TokenRefresher(getIt(instanceName: publicDio), getIt()),
    )
    ..registerLazySingleton<Dio>(
      () => createDio(
        authInterceptor: DioInterceptor(
          getIt(),
          getIt(),
          getIt(instanceName: publicDio),
        ),
        offline: OfflineInterceptor(
          getIt(instanceName: answersStore),
          getIt(),
          getIt(),
        ),
      ),
    )
    // Offline
    ..registerLazySingleton<LocalStore>(
      () => HiveStore(answersStore),
      instanceName: answersStore,
    )
    ..registerLazySingleton<LocalStore>(
      () => HiveStore(changesStore),
      instanceName: changesStore,
    )
    ..registerLazySingleton<Outbox>(
      () => Outbox(getIt(instanceName: changesStore), getIt(), getIt.call),
    )
    // Auth
    ..registerLazySingleton<AuthRemoteDataSource>(
      () => AuthRemoteDataSource(
        publicDio: getIt(instanceName: publicDio),
        dio: getIt(),
      ),
    )
    ..registerLazySingleton<AuthRepository>(
      () => AuthRepositoryImpl(getIt(), getIt()),
    )
    ..registerLazySingleton<SignIn>(() => SignIn(getIt()))
    ..registerLazySingleton<SignOut>(() => SignOut(getIt()))
    ..registerFactory<SignInCubit>(() => SignInCubit(getIt()));
  registerProducts(getIt);
  registerOrders(getIt);
  getIt.registerLazySingleton<LiveClient>(
    () => LiveClient(getIt(), getIt(), getIt()),
  );
  registerSupport(getIt);
}
