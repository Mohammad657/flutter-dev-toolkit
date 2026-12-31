import 'package:shop_app/core/config/environment.dart';

abstract final class ApiEndpoints {
  static const _override = String.fromEnvironment('API_BASE_URL');

  /// From the environment. For one run only, another address can be given:
  /// `flutter run --dart-define=API_BASE_URL=http://192.168.1.5:8001/`
  static final baseUrl = _override.isEmpty
      ? Environment.current.baseUrl
      : _override;

  static const signIn = 'auth/login';
  static const refreshToken = 'auth/refresh';
  static const signOut = 'auth/logout';
  static const getProducts = 'products';
  static const createProduct = 'products';
  static String getProduct(String id) => 'products/${Uri.encodeComponent(id)}';
  static String updateProduct(String id) =>
      'products/${Uri.encodeComponent(id)}';
  static String deleteProduct(String id) =>
      'products/${Uri.encodeComponent(id)}';
  static const getOrders = 'orders';
  static const createOrder = 'orders';
  static String createPhoto(String id) =>
      'products/${Uri.encodeComponent(id)}/photo';
  static String downloadInvoice(String id) =>
      'orders/${Uri.encodeComponent(id)}/invoice';
  static const watchOrderEvents = 'order-events';
  static const watchChat = 'chat';
}
