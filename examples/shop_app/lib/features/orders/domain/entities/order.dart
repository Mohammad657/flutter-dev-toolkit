import 'package:shop_app/features/orders/domain/entities/order_line.dart';

class Order {
  const Order({
    this.id,
    this.customer,
    this.total,
    this.createdAt,
    this.lines = const [],
    this.extra,
  });

  final int? id;
  final String? customer;
  final double? total;
  final DateTime? createdAt;
  final List<OrderLine> lines;
  final String? extra;
}
