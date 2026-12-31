import 'package:shop_app/features/products/domain/entities/product_category.dart';

class Product {
  const Product({
    this.id,
    this.category,
    this.tags = const [],
    this.madeAt,
    this.title,
    this.price,
    this.inStock,
  });

  final int? id;
  final ProductCategory? category;
  final List<String> tags;
  final DateTime? madeAt;
  final String? title;
  final double? price;
  final bool? inStock;
}
