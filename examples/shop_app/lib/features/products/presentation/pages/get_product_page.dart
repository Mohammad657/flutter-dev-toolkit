import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';
import 'package:shop_app/features/products/presentation/cubit/delete_product_cubit.dart';
import 'package:shop_app/features/products/domain/entities/delete_product_params.dart';
import 'package:shop_app/features/products/presentation/cubit/get_product_cubit.dart';

class GetProductPage extends StatefulWidget {
  const GetProductPage({required this.params, required this.onEdit, super.key});

  final GetProductParams params;
  final Future<bool?> Function(Product data) onEdit;

  @override
  State<GetProductPage> createState() => _GetProductPageState();
}

class _GetProductPageState extends State<GetProductPage> {
  bool _changed = false;

  Future<void> _load() => context.read<GetProductCubit>().load(widget.params);

  Future<void> _edit(Product data) async {
    if (!(await widget.onEdit(data) ?? false) || !mounted) return;
    setState(() => _changed = true);
    await _load();
  }

  Future<void> _delete() async {
    final sure = await showDialog<bool>(
      context: context,
      builder: (dialog) => AlertDialog(
        title: const Text(AppStrings.deleteQuestion),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(dialog),
            child: const Text(AppStrings.cancel),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(dialog, true),
            child: const Text(AppStrings.delete),
          ),
        ],
      ),
    );
    if (!(sure ?? false) || !mounted) return;
    context.read<DeleteProductCubit>().submit(
      DeleteProductParams(id: widget.params.id),
    );
  }

  @override
  Widget build(BuildContext context) {
    final page = Scaffold(
      appBar: AppBar(
        title: const Text(AppStrings.getProductTitle),
        actions: [
          BlocBuilder<GetProductCubit, RequestState<Product>>(
            builder: (context, state) => IconButton(
              onPressed: state is RequestSuccess<Product>
                  ? () => _edit(state.data)
                  : null,
              tooltip: AppStrings.edit,
              icon: const Icon(Icons.edit),
            ),
          ),
          IconButton(
            onPressed: _delete,
            tooltip: AppStrings.delete,
            icon: const Icon(Icons.delete),
          ),
        ],
      ),
      body: BlocBuilder<GetProductCubit, RequestState<Product>>(
        builder: (context, state) => switch (state) {
          RequestInitial() ||
          RequestLoading() => const Center(child: CircularProgressIndicator()),
          RequestFailure(:final failure) => FailureView(
            failure: failure,
            onRetry: _load,
          ),
          RequestSuccess(:final data) => RefreshIndicator(
            onRefresh: _load,
            child: ListView(
              children: [
                ListTile(
                  title: const Text(AppStrings.fieldId),
                  subtitle: Text('${data.id ?? '-'}'),
                ),
                ListTile(
                  title: const Text(AppStrings.fieldMadeAt),
                  subtitle: Text('${data.madeAt ?? '-'}'),
                ),
                ListTile(
                  title: const Text(AppStrings.fieldTitle),
                  subtitle: Text(data.title ?? '-'),
                ),
                ListTile(
                  title: const Text(AppStrings.fieldPrice),
                  subtitle: Text('${data.price ?? '-'}'),
                ),
                ListTile(
                  title: const Text(AppStrings.fieldInStock),
                  subtitle: Text('${data.inStock ?? '-'}'),
                ),
              ],
            ),
          ),
        },
      ),
    );
    // Tells the list behind this page to load again.
    return PopScope<Object?>(
      canPop: !_changed,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) Navigator.pop(context, true);
      },
      child: BlocListener<DeleteProductCubit, RequestState<void>>(
        listener: (context, state) {
          if (state is RequestFailure<void>) {
            ScaffoldMessenger.of(
              context,
            ).showSnackBar(SnackBar(content: Text(failureText(state.failure))));
            if (state.failure is KeptOffline) Navigator.pop(context, true);
          }
          if (state is RequestSuccess<void>) {
            Navigator.pop(context, true);
          }
        },
        child: page,
      ),
    );
  }
}
