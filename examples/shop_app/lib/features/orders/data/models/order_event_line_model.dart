import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/orders/domain/entities/order_event_line.dart';

class OrderEventLineModel extends OrderEventLine {
  const OrderEventLineModel({super.productId, super.title, super.count});

  factory OrderEventLineModel.fromJson(Map<String, dynamic> json) =>
      OrderEventLineModel(
        productId: readInt(json['product_id']),
        title: readString(json['title']),
        count: readInt(json['count']),
      );
}
