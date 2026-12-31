import 'package:shop_app/features/orders/domain/entities/order_event_line.dart';

class OrderEvent {
  const OrderEvent({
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
  final List<OrderEventLine> lines;
  final String? extra;
}
