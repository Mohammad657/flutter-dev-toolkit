class UpdateProductParams {
  const UpdateProductParams({
    required this.id,
    required this.title,
    required this.price,
    required this.inStock,
  });

  final String id;
  final String title;
  final double price;
  final bool inStock;
}
