import 'package:shop_app/core/error/failure.dart';

/// The state of a list that loads one page after the other.
class PagedState<T> {
  const PagedState({
    this.items = const [],
    this.loading = false,
    this.refreshing = false,
    this.done = false,
    this.failure,
  });

  final List<T> items;
  final bool loading;

  /// The first page loads again, and [items] are still the old ones.
  final bool refreshing;

  /// There are no more pages.
  final bool done;
  final Failure? failure;
}
