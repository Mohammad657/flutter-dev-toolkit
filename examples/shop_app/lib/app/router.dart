import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';
import 'package:shop_app/app/injection.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/features/auth/domain/usecases/sign_out.dart';
import 'package:shop_app/features/auth/presentation/cubit/sign_in_cubit.dart';
import 'package:shop_app/features/auth/presentation/pages/sign_in_page.dart';
import 'package:shop_app/features/home/presentation/pages/home_page.dart';
import 'package:shop_app/features/products/domain/entities/get_products_params.dart';
import 'package:shop_app/features/products/presentation/cubit/get_products_cubit.dart';
import 'package:shop_app/features/products/presentation/pages/get_products_page.dart';
import 'package:shop_app/features/products/presentation/cubit/create_product_cubit.dart';
import 'package:shop_app/features/products/presentation/pages/create_product_page.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';
import 'package:shop_app/features/products/presentation/cubit/get_product_cubit.dart';
import 'package:shop_app/features/products/presentation/pages/get_product_page.dart';
import 'package:shop_app/features/products/presentation/cubit/delete_product_cubit.dart';
import 'package:shop_app/features/products/presentation/cubit/update_product_cubit.dart';
import 'package:shop_app/features/products/presentation/pages/update_product_page.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/orders/presentation/cubit/get_orders_cubit.dart';
import 'package:shop_app/features/orders/presentation/pages/get_orders_page.dart';
import 'package:shop_app/features/orders/presentation/cubit/create_order_cubit.dart';
import 'package:shop_app/features/orders/presentation/pages/create_order_page.dart';
import 'package:shop_app/features/products/presentation/cubit/create_photo_cubit.dart';
import 'package:shop_app/features/products/presentation/pages/create_photo_page.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/features/orders/presentation/cubit/download_invoice_cubit.dart';
import 'package:shop_app/features/orders/presentation/pages/download_invoice_page.dart';
import 'package:shop_app/features/orders/presentation/cubit/watch_order_events_cubit.dart';
import 'package:shop_app/features/orders/presentation/pages/watch_order_events_page.dart';
import 'package:shop_app/features/support/presentation/cubit/watch_chat_cubit.dart';
import 'package:shop_app/features/support/presentation/pages/watch_chat_page.dart';

abstract final class Routes {
  static const splash = '/splash';
  static const signIn = '/sign-in';
  static const home = '/';
  static const getProducts = '/products/get-products';
  static const createProduct = '/products/create-product';
  static const getProduct = '/products/get-product/:id';
  static String getProductPath(String id) =>
      '/products/get-product/${Uri.encodeComponent(id)}';
  static const updateProduct = '/products/update-product/:id';
  static String updateProductPath(String id) =>
      '/products/update-product/${Uri.encodeComponent(id)}';
  static const getOrders = '/orders/get-orders';
  static const createOrder = '/orders/create-order';
  static const createPhoto = '/products/create-photo/:id';
  static String createPhotoPath(String id) =>
      '/products/create-photo/${Uri.encodeComponent(id)}';
  static const downloadInvoice = '/orders/download-invoice/:id';
  static String downloadInvoicePath(String id) =>
      '/orders/download-invoice/${Uri.encodeComponent(id)}';
  static const watchOrderEvents = '/orders/watch-order-events';
  static const watchChat = '/support/watch-chat';
}

GoRouter createRouter(SessionManager session) {
  return GoRouter(
    initialLocation: Routes.splash,
    refreshListenable: session,
    redirect: (context, state) {
      final location = state.matchedLocation;
      final onAuthPage = location == Routes.signIn;
      return switch (session.status) {
        SessionStatus.unknown =>
          location == Routes.splash ? null : Routes.splash,
        SessionStatus.signedOut => onAuthPage ? null : Routes.signIn,
        SessionStatus.signedIn =>
          onAuthPage || location == Routes.splash ? Routes.home : null,
      };
    },
    routes: [
      GoRoute(
        path: Routes.splash,
        builder: (context, state) =>
            const Scaffold(body: Center(child: CircularProgressIndicator())),
      ),
      GoRoute(
        path: Routes.signIn,
        builder: (context, state) => BlocProvider<SignInCubit>(
          create: (_) => getIt(),
          child: const SignInPage(),
        ),
      ),
      GoRoute(
        path: Routes.home,
        builder: (context, state) => HomePage(
          onSignOut: () => getIt<SignOut>().call(),
          onOpen: (entry) => context.push(switch (entry) {
            HomeEntry.products => Routes.getProducts,
            HomeEntry.orders => Routes.getOrders,
            HomeEntry.newOrders => Routes.watchOrderEvents,
            HomeEntry.chat => Routes.watchChat,
          }),
        ),
      ),
      GoRoute(
        path: Routes.getProducts,
        builder: (context, state) {
          const params = GetProductsParams();
          return BlocProvider<GetProductsCubit>(
            create: (_) => getIt<GetProductsCubit>()..load(params),
            child: GetProductsPage(
              onOpen: (item) =>
                  context.push<bool>(Routes.getProductPath('${item.id}')),
              onCreate: () => context.push<bool>(Routes.createProduct),
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.createProduct,
        builder: (context, state) {
          return BlocProvider<CreateProductCubit>(
            create: (_) => getIt(),
            child: CreateProductPage(
              onDone: () {
                if (context.canPop()) context.pop(true);
              },
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.getProduct,
        builder: (context, state) {
          final params = GetProductParams(id: state.pathParameters['id']!);
          return MultiBlocProvider(
            providers: [
              BlocProvider<GetProductCubit>(
                create: (_) => getIt<GetProductCubit>()..load(params),
              ),
              BlocProvider<DeleteProductCubit>(create: (_) => getIt()),
            ],
            child: GetProductPage(
              params: params,
              onEdit: (data) => context.push<bool>(
                Routes.updateProductPath(params.id),
                extra: data,
              ),
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.updateProduct,
        builder: (context, state) {
          return BlocProvider<UpdateProductCubit>(
            create: (_) => getIt(),
            child: UpdateProductPage(
              id: state.pathParameters['id']!,
              initial: switch (state.extra) {
                final Product data => data,
                _ => null,
              },
              onDone: () {
                if (context.canPop()) context.pop(true);
              },
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.getOrders,
        builder: (context, state) {
          return BlocProvider<GetOrdersCubit>(
            create: (_) => getIt<GetOrdersCubit>()..load(),
            child: GetOrdersPage(
              onCreate: () => context.push<bool>(Routes.createOrder),
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.createOrder,
        builder: (context, state) {
          return BlocProvider<CreateOrderCubit>(
            create: (_) => getIt(),
            child: CreateOrderPage(
              onDone: () {
                if (context.canPop()) context.pop(true);
              },
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.createPhoto,
        builder: (context, state) {
          return BlocProvider<CreatePhotoCubit>(
            create: (_) => getIt(),
            child: CreatePhotoPage(
              id: state.pathParameters['id']!,
              onDone: () {
                if (context.canPop()) context.pop(true);
              },
            ),
          );
        },
      ),
      GoRoute(
        path: Routes.downloadInvoice,
        builder: (context, state) {
          final params = DownloadInvoiceParams(id: state.pathParameters['id']!);
          return BlocProvider<DownloadInvoiceCubit>(
            create: (_) => getIt(),
            child: DownloadInvoicePage(params: params),
          );
        },
      ),
      GoRoute(
        path: Routes.watchOrderEvents,
        builder: (context, state) {
          return BlocProvider<WatchOrderEventsCubit>(
            create: (_) => getIt<WatchOrderEventsCubit>()..load(),
            child: const WatchOrderEventsPage(),
          );
        },
      ),
      GoRoute(
        path: Routes.watchChat,
        builder: (context, state) {
          return BlocProvider<WatchChatCubit>(
            create: (_) => getIt<WatchChatCubit>()..load(),
            child: const WatchChatPage(),
          );
        },
      ),
    ],
  );
}
