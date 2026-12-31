import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/orders/data/models/order_line_model.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';

class OrderModel extends Order {
  const OrderModel({
    super.id,
    super.customer,
    super.total,
    super.createdAt,
    super.lines,
    super.extra,
  });

  factory OrderModel.fromJson(Map<String, dynamic> json) => OrderModel(
    id: readInt(json['id']),
    customer: readString(json['customer']),
    total: readDouble(json['total']),
    createdAt: readDateTime(json['created_at']),
    lines: readObjects(json['lines'], OrderLineModel.fromJson),
    extra: readString(json['extra']),
  );
}
