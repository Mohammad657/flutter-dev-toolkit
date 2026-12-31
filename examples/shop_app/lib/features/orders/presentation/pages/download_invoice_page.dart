import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/features/orders/presentation/cubit/download_invoice_cubit.dart';

class DownloadInvoicePage extends StatelessWidget {
  const DownloadInvoicePage({required this.params, super.key});

  final DownloadInvoiceParams params;

  @override
  Widget build(BuildContext context) {
    final cubit = context.read<DownloadInvoiceCubit>();
    void download() => cubit.submit(params);
    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.downloadInvoiceTitle)),
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: BlocBuilder<DownloadInvoiceCubit, RequestState<String>>(
            builder: (context, state) => switch (state) {
              RequestInitial() => FilledButton.icon(
                onPressed: download,
                icon: const Icon(Icons.download),
                label: const Text(AppStrings.download),
              ),
              RequestLoading() => ValueListenableBuilder(
                valueListenable: cubit.progress,
                builder: (_, value, _) => LinearProgressIndicator(value: value),
              ),
              RequestFailure(:final failure) => FailureView(
                failure: failure,
                onRetry: download,
              ),
              RequestSuccess(:final data) => Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  const Text(AppStrings.savedIn),
                  const SizedBox(height: 8),
                  SelectableText(data, textDirection: TextDirection.ltr),
                ],
              ),
            },
          ),
        ),
      ),
    );
  }
}
