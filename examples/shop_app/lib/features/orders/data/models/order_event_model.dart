import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/orders/data/models/order_event_line_model.dart';
import 'package:shop_app/features/orders/domain/entities/order_event.dart';

class OrderEventModel extends OrderEvent {
  const OrderEventModel({
    super.id,
    super.customer,
    super.total,
    super.createdAt,
    super.lines,
    super.extra,
  });

  factory OrderEventModel.fromJson(Map<String, dynamic> json) =>
      OrderEventModel(
        id: readInt(json['id']),
        customer: readString(json['customer']),
        total: readDouble(json['total']),
        createdAt: readDateTime(json['created_at']),
        lines: readObjects(json['lines'], OrderEventLineModel.fromJson),
        extra: readString(json['extra']),
      );
}
