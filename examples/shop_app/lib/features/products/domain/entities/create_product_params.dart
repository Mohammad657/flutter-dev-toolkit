class CreateProductParams {
  const CreateProductParams({
    required this.title,
    required this.price,
    required this.inStock,
  });

  final String title;
  final double price;
  final bool inStock;
}
