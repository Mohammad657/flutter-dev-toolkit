import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/core/utils/validators.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';
import 'package:shop_app/features/orders/presentation/cubit/create_order_cubit.dart';

class CreateOrderPage extends StatefulWidget {
  const CreateOrderPage({required this.onDone, super.key});

  final VoidCallback onDone;

  @override
  State<CreateOrderPage> createState() => _CreateOrderPageState();
}

class _CreateOrderPageState extends State<CreateOrderPage> {
  final _formKey = GlobalKey<FormState>();
  final _customer = TextEditingController();
  final _note = TextEditingController();

  @override
  void dispose() {
    _customer.dispose();
    _note.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) return;

    FocusScope.of(context).unfocus();
    context.read<CreateOrderCubit>().submit(
      CreateOrderParams(
        customer: _customer.text.trim(),
        note: _note.text.trim().isEmpty ? null : _note.text.trim(),
      ),
    );
  }

  void _show(String text) => ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(text)));

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.createOrderTitle)),
      body: BlocConsumer<CreateOrderCubit, RequestState<Order>>(
        listener: (context, state) {
          if (state is RequestFailure<Order>) {
            _show(failureText(state.failure));
            if (state.failure is KeptOffline) widget.onDone();
          }
          if (state is RequestSuccess<Order>) {
            _show(AppStrings.saved);
            widget.onDone();
          }
        },
        builder: (context, state) {
          final loading = state is RequestLoading<Order>;
          return SingleChildScrollView(
            padding: const EdgeInsets.all(16),
            child: Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  TextFormField(
                    controller: _customer,
                    decoration: const InputDecoration(
                      labelText: AppStrings.fieldCustomer,
                      border: OutlineInputBorder(),
                    ),
                    validator: Validators.required,
                    textInputAction: TextInputAction.next,
                  ),
                  const SizedBox(height: 16),
                  TextFormField(
                    controller: _note,
                    decoration: const InputDecoration(
                      labelText: AppStrings.fieldNote,
                      border: OutlineInputBorder(),
                    ),
                    textInputAction: TextInputAction.done,
                    onFieldSubmitted: (_) => _submit(),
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
