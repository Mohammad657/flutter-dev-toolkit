import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/presentation/failure_view.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/photo.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';
import 'package:shop_app/core/files/app_file.dart';
import 'package:shop_app/core/files/pick_file.dart';
import 'package:shop_app/features/products/presentation/cubit/create_photo_cubit.dart';

class CreatePhotoPage extends StatefulWidget {
  const CreatePhotoPage({required this.id, required this.onDone, super.key});

  final String id;
  final VoidCallback onDone;

  @override
  State<CreatePhotoPage> createState() => _CreatePhotoPageState();
}

class _CreatePhotoPageState extends State<CreatePhotoPage> {
  final _formKey = GlobalKey<FormState>();
  AppFile? _photo;
  final _caption = TextEditingController();

  @override
  void dispose() {
    _caption.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) return;
    final photo = _photo;
    if (photo == null) {
      _show(AppStrings.chooseFile);
      return;
    }
    FocusScope.of(context).unfocus();
    context.read<CreatePhotoCubit>().submit(
      CreatePhotoParams(
        id: widget.id,
        photo: photo,
        caption: _caption.text.trim().isEmpty ? null : _caption.text.trim(),
      ),
    );
  }

  void _show(String text) => ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(text)));

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text(AppStrings.createPhotoTitle)),
      body: BlocConsumer<CreatePhotoCubit, RequestState<Photo>>(
        listener: (context, state) {
          if (state is RequestFailure<Photo>) {
            _show(failureText(state.failure));
            if (state.failure is KeptOffline) widget.onDone();
          }
          if (state is RequestSuccess<Photo>) {
            _show(AppStrings.saved);
            widget.onDone();
          }
        },
        builder: (context, state) {
          final loading = state is RequestLoading<Photo>;
          return SingleChildScrollView(
            padding: const EdgeInsets.all(16),
            child: Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  OutlinedButton.icon(
                    onPressed: loading
                        ? null
                        : () async {
                            final file = await pickFile();
                            if (file == null || !mounted) return;
                            setState(() => _photo = file);
                          },
                    icon: const Icon(Icons.attach_file),
                    label: Text(_photo?.name ?? AppStrings.fieldPhoto),
                  ),
                  const SizedBox(height: 16),
                  TextFormField(
                    controller: _caption,
                    decoration: const InputDecoration(
                      labelText: AppStrings.fieldCaption,
                      border: OutlineInputBorder(),
                    ),
                    textInputAction: TextInputAction.done,
                    onFieldSubmitted: (_) => _submit(),
                  ),
                  const SizedBox(height: 16),
                  FilledButton(
                    onPressed: loading ? null : _submit,
                    child: loading
                        ? SizedBox.square(
                            dimension: 20,
                            child: ValueListenableBuilder(
                              valueListenable: context
                                  .read<CreatePhotoCubit>()
                                  .progress,
                              builder: (_, value, _) =>
                                  CircularProgressIndicator(
                                    strokeWidth: 2,
                                    value: value,
                                  ),
                            ),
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
