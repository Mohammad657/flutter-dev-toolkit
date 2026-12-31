import 'package:get_it/get_it.dart';
import 'package:shop_app/features/products/data/datasources/products_remote_data_source.dart';
import 'package:shop_app/features/products/data/repositories/products_repository_impl.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';
import 'package:shop_app/features/products/domain/usecases/get_products.dart';
import 'package:shop_app/features/products/presentation/cubit/get_products_cubit.dart';
import 'package:shop_app/features/products/domain/usecases/create_product.dart';
import 'package:shop_app/features/products/presentation/cubit/create_product_cubit.dart';
import 'package:shop_app/features/products/domain/usecases/get_product.dart';
import 'package:shop_app/features/products/presentation/cubit/get_product_cubit.dart';
import 'package:shop_app/features/products/domain/usecases/update_product.dart';
import 'package:shop_app/features/products/presentation/cubit/update_product_cubit.dart';
import 'package:shop_app/features/products/domain/usecases/delete_product.dart';
import 'package:shop_app/features/products/presentation/cubit/delete_product_cubit.dart';
import 'package:shop_app/features/products/domain/usecases/create_photo.dart';
import 'package:shop_app/features/products/presentation/cubit/create_photo_cubit.dart';

void registerProducts(GetIt getIt) {
  getIt
    ..registerLazySingleton<ProductsRemoteDataSource>(
      () => ProductsRemoteDataSource(getIt()),
    )
    ..registerLazySingleton<ProductsRepository>(
      () => ProductsRepositoryImpl(getIt()),
    )
    ..registerLazySingleton<GetProducts>(() => GetProducts(getIt()))
    ..registerFactory<GetProductsCubit>(() => GetProductsCubit(getIt()));
  getIt
    ..registerLazySingleton<CreateProduct>(() => CreateProduct(getIt()))
    ..registerFactory<CreateProductCubit>(() => CreateProductCubit(getIt()));
  getIt
    ..registerLazySingleton<GetProduct>(() => GetProduct(getIt()))
    ..registerFactory<GetProductCubit>(() => GetProductCubit(getIt()));
  getIt
    ..registerLazySingleton<UpdateProduct>(() => UpdateProduct(getIt()))
    ..registerFactory<UpdateProductCubit>(() => UpdateProductCubit(getIt()));
  getIt
    ..registerLazySingleton<DeleteProduct>(() => DeleteProduct(getIt()))
    ..registerFactory<DeleteProductCubit>(() => DeleteProductCubit(getIt()));
  getIt
    ..registerLazySingleton<CreatePhoto>(() => CreatePhoto(getIt()))
    ..registerFactory<CreatePhotoCubit>(() => CreatePhotoCubit(getIt()));
}
