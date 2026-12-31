import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/orders/domain/entities/order_line.dart';

class OrderLineModel extends OrderLine {
  const OrderLineModel({super.productId, super.title, super.count});

  factory OrderLineModel.fromJson(Map<String, dynamic> json) => OrderLineModel(
    productId: readInt(json['product_id']),
    title: readString(json['title']),
    count: readInt(json['count']),
  );
}
