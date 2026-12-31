import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/core/utils/validators.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/update_product_params.dart';
import 'package:shop_app/features/products/presentation/cubit/update_product_cubit.dart';

class UpdateProductPage extends StatefulWidget {
  const UpdateProductPage({
    required this.id,
    this.initial,
    required this.onDone,
    super.key,
  });

  final String id;

  /// What the fields show at first.
  final Product? initial;
  final VoidCallback onDone;

  @override
  State<UpdateProductPage> createState() => _UpdateProductPageState();
}

class _UpdateProductPageState extends State<UpdateProductPage> {
  final _formKey = GlobalKey<FormState>();
  late final _title = TextEditingController(text: widget.initial?.title);
  late final _price = TextEditingController(
    text: widget.initial?.price?.toString(),
  );
  late bool _inStock = widget.initial?.inStock ?? true;

  @override
  void dispose() {
    _title.dispose();
    _price.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) return;

    FocusScope.of(context).unfocus();
    context.read<UpdateProductCubit>().submit(
      UpdateProductParams(
        id: widget.id,
        title: _title.text.trim(),
        price: double.parse(_price.text.trim()),
        inStock: _inStock,
      ),
    );
  }

  void _show(String text) => ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(text)));

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.updateProductTitle)),
      body: BlocConsumer<UpdateProductCubit, RequestState<Product>>(
        listener: (context, state) {
          if (state is RequestFailure<Product>) {
            _show(failureText(state.failure));
            if (state.failure is KeptOffline) widget.onDone();
          }
          if (state is RequestSuccess<Product>) {
            _show(AppStrings.saved);
            widget.onDone();
          }
        },
        builder: (context, state) {
          final loading = state is RequestLoading<Product>;
          return SingleChildScrollView(
            padding: const EdgeInsets.all(16),
            child: Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  TextFormField(
                    controller: _title,
                    decoration: const InputDecoration(
                      labelText: AppStrings.fieldTitle,
                      border: OutlineInputBorder(),
                    ),
                    validator: Validators.required,
                    textInputAction: TextInputAction.next,
                  ),
                  const SizedBox(height: 16),
                  TextFormField(
                    controller: _price,
                    decoration: const InputDecoration(
                      labelText: AppStrings.fieldPrice,
                      border: OutlineInputBorder(),
                    ),
                    keyboardType: const TextInputType.numberWithOptions(
                      decimal: true,
                    ),
                    validator: Validators.decimal,
                    textInputAction: TextInputAction.done,
                    onFieldSubmitted: (_) => _submit(),
                  ),
                  const SizedBox(height: 16),
                  SwitchListTile(
                    title: const Text(AppStrings.fieldInStock),
                    contentPadding: EdgeInsets.zero,
                    value: _inStock,
                    onChanged: (value) => setState(() => _inStock = value),
                  ),
                  const SizedBox(height: 16),
                  FilledButton(
                    onPressed: loading ? null : _submit,
                    child: loading
                        ? const SizedBox.square(
                            dimension: 20,
                            child: CircularProgressIndicator(strokeWidth: 2),
                          )
                        : const Text(AppStrings.save),
                  ),
                ],
              ),
            ),
          );
        },
      ),
    );
  }
}
