import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/utils/validators.dart';
import 'package:shop_app/features/auth/domain/entities/sign_in_params.dart';
import 'package:shop_app/features/auth/presentation/cubit/sign_in_cubit.dart';
import 'package:shop_app/features/auth/presentation/cubit/submit_state.dart';
import 'package:shop_app/features/auth/presentation/widgets/app_text_field.dart';
import 'package:shop_app/features/auth/presentation/widgets/auth_scaffold.dart';
import 'package:shop_app/features/auth/presentation/widgets/messages.dart';

class SignInPage extends StatefulWidget {
  const SignInPage({super.key});

  @override
  State<SignInPage> createState() => _SignInPageState();
}

class _SignInPageState extends State<SignInPage> {
  final _formKey = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) return;
    FocusScope.of(context).unfocus();
    context.read<SignInCubit>().submit(
      SignInParams(email: _email.text.trim(), password: _password.text),
    );
  }

  @override
  Widget build(BuildContext context) {
    return BlocConsumer<SignInCubit, SubmitState>(
      listener: (context, state) {
        if (state is SubmitFailure) showFailure(context, state.failure);
      },
      builder: (context, state) {
        final loading = state is SubmitInProgress;
        return AuthScaffold(
          title: AppStrings.signIn,
          formKey: _formKey,
          children: [
            AppTextField(
              label: AppStrings.fieldEmail,
              controller: _email,
              keyboardType: TextInputType.emailAddress,
              autofillHints: const [AutofillHints.email],
              validator: Validators.email,
            ),
            const SizedBox(height: 16),
            AppTextField(
              label: AppStrings.fieldPassword,
              controller: _password,
              obscure: true,
              autofillHints: const [AutofillHints.password],
              validator: Validators.required,
              onSubmitted: loading ? null : _submit,
            ),
            const SizedBox(height: 16),
            FilledButton(
              onPressed: loading ? null : _submit,
              child: loading
                  ? const SizedBox.square(
                      dimension: 20,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Text(AppStrings.signIn),
            ),
          ],
        );
      },
    );
  }
}
