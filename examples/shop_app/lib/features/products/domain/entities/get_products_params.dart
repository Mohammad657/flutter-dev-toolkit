class GetProductsParams {
  const GetProductsParams({
    this.page = 1,
    this.limit = 20,
    this.q,
    this.sort,
    this.priceGte,
  });

  final int page;
  final int limit;
  final String? q;
  final String? sort;
  final String? priceGte;
}
