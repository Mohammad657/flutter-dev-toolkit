import 'dart:async';

import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/paged_state.dart';
import 'package:shop_app/core/presentation/paged_tail.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_products_params.dart';
import 'package:shop_app/features/products/presentation/cubit/get_products_cubit.dart';

class GetProductsPage extends StatefulWidget {
  const GetProductsPage({
    required this.onOpen,
    required this.onCreate,
    super.key,
  });

  final Future<bool?> Function(Product item) onOpen;
  final Future<bool?> Function() onCreate;

  @override
  State<GetProductsPage> createState() => _GetProductsPageState();
}

class _GetProductsPageState extends State<GetProductsPage> {
  final _scroll = ScrollController();
  final _search = TextEditingController();
  Timer? _typing;
  String? _sort;
  String? _priceGte;

  @override
  void dispose() {
    _typing?.cancel();
    _search.dispose();
    _scroll.dispose();
    super.dispose();
  }

  void _searchLater(String _) {
    _typing?.cancel();
    _typing = Timer(const Duration(milliseconds: 400), _load);
  }

  /// Loads the first page and shows its beginning.
  Future<void> _load() {
    if (_scroll.hasClients) _scroll.jumpTo(0);
    return context.read<GetProductsCubit>().load(
      GetProductsParams(
        q: _search.text.trim().isEmpty ? null : _search.text.trim(),
        sort: _sort,
        priceGte: _priceGte,
      ),
    );
  }

  /// Loads again when the page that was opened changed something.
  Future<void> _reloadAfter(Future<bool?> page) async {
    if ((await page ?? false) && mounted) await _load();
  }

  Future<void> _filter() async {
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (sheet) => SingleChildScrollView(
        padding: EdgeInsets.fromLTRB(
          16,
          24,
          16,
          16 + MediaQuery.viewInsetsOf(sheet).bottom,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            DropdownButtonFormField<String?>(
              initialValue: _sort,
              decoration: const InputDecoration(
                labelText: AppStrings.fieldSort,
                border: OutlineInputBorder(),
              ),
              items: const [
                DropdownMenuItem(child: Text('-')),
                DropdownMenuItem(value: 'title', child: Text('title')),
                DropdownMenuItem(value: 'price', child: Text('price')),
                DropdownMenuItem(value: '-price', child: Text('-price')),
              ],
              onChanged: (value) => _sort = value,
            ),
            const SizedBox(height: 16),
            TextFormField(
              initialValue: _priceGte,
              decoration: const InputDecoration(
                labelText: AppStrings.fieldPriceGte,
                border: OutlineInputBorder(),
              ),
              onChanged: (value) =>
                  _priceGte = value.trim().isEmpty ? null : value.trim(),
            ),
            const SizedBox(height: 16),
            FilledButton(
              onPressed: () => Navigator.pop(sheet),
              child: const Text(AppStrings.apply),
            ),
            TextButton(
              onPressed: () {
                _sort = null;
                _priceGte = null;
                Navigator.pop(sheet);
              },
              child: const Text(AppStrings.clearFilters),
            ),
          ],
        ),
      ),
    );
    if (!mounted) return;
    setState(() {});
    await _load();
  }

  @override
  Widget build(BuildContext context) {
    final cubit = context.read<GetProductsCubit>();
    return Scaffold(
      appBar: AppBar(
        title: const Text(AppStrings.getProductsTitle),
        actions: [
          IconButton(
            onPressed: _filter,
            tooltip: AppStrings.filter,
            icon: Badge(
              isLabelVisible: _sort != null || _priceGte != null,
              child: const Icon(Icons.filter_list),
            ),
          ),
        ],
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(72),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
            child: TextField(
              controller: _search,
              onChanged: _searchLater,
              textInputAction: TextInputAction.search,
              decoration: const InputDecoration(
                hintText: AppStrings.search,
                prefixIcon: Icon(Icons.search),
                border: OutlineInputBorder(),
              ),
            ),
          ),
        ),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _reloadAfter(widget.onCreate()),
        tooltip: AppStrings.add,
        child: const Icon(Icons.add),
      ),
      body: BlocBuilder<GetProductsCubit, PagedState<Product>>(
        builder: (context, state) {
          final items = state.items;
          final failure = state.failure;
          if (items.isEmpty && failure != null) {
            return FailureView(failure: failure, onRetry: cubit.retry);
          }
          if (items.isEmpty && !state.done) {
            return const Center(child: CircularProgressIndicator());
          }
          return Column(
            children: [
              if (state.refreshing) const LinearProgressIndicator(),
              Expanded(
                child: RefreshIndicator(
                  onRefresh: _load,
                  child: items.isEmpty
                      // Scrollable, so that pull to refresh works here too.
                      ? ListView(
                          padding: const EdgeInsets.all(48),
                          children: const [
                            Center(child: Text(AppStrings.noData)),
                          ],
                        )
                      : ListView.separated(
                          controller: _scroll,
                          physics: const AlwaysScrollableScrollPhysics(),
                          itemCount: items.length + 1,
                          separatorBuilder: (_, _) => const Divider(height: 1),
                          itemBuilder: (context, index) {
                            if (index == items.length) {
                              return PagedTail(
                                state: state,
                                onMore: cubit.more,
                                onRetry: cubit.retry,
                              );
                            }
                            final item = items[index];
                            return ListTile(
                              title: Text(item.title ?? ''),
                              subtitle: Text('${item.price ?? ''}'),
                              onTap: item.id == null
                                  ? null
                                  : () => _reloadAfter(widget.onOpen(item)),
                            );
                          },
                        ),
                ),
              ),
            ],
          );
        },
      ),
    );
  }
}
