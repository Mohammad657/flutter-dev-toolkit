import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/paged_state.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_products_params.dart';
import 'package:shop_app/features/products/domain/usecases/get_products.dart';

class GetProductsCubit extends Cubit<PagedState<Product>> {
  GetProductsCubit(this._getProducts) : super(const PagedState());

  final GetProducts _getProducts;
  GetProductsParams? _params;
  int _pages = 0;
  int _latest = 0;

  /// Starts again at the first page.
  Future<void> load(GetProductsParams params) {
    _params = params;
    return _fetch(first: true);
  }

  Future<void> more() async {
    if (state.loading || state.done || state.failure != null) return;
    await _fetch(first: false);
  }

  Future<void> retry() => _fetch(first: state.items.isEmpty);

  Future<void> _fetch({required bool first}) async {
    final params = _params;
    if (params == null) return;
    final request = ++_latest;
    if (first) _pages = 0;
    emit(PagedState(items: state.items, loading: true, refreshing: first));
    final result = await _getProducts(
      GetProductsParams(
        page: params.page + _pages,
        limit: params.limit,
        q: params.q,
        sort: params.sort,
        priceGte: params.priceGte,
      ),
    );
    // The page was closed, or a newer request is running.
    if (isClosed || request != _latest) return;
    final old = first ? const <Product>[] : state.items;
    switch (result) {
      case Ok(:final value):
        _pages++;
        // New items on the server move the others to the next page.
        final known = {for (final item in old) item.id};
        final fresh = [
          for (final item in value)
            if (!known.contains(item.id)) item,
        ];
        emit(PagedState(items: [...old, ...fresh], done: fresh.isEmpty));
      case Err(:final failure):
        emit(PagedState(items: old, failure: failure));
    }
  }
}
