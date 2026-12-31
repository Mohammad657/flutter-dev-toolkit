import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/auth/domain/entities/sign_in_params.dart';
import 'package:shop_app/features/auth/domain/usecases/sign_in.dart';
import 'package:shop_app/features/auth/presentation/cubit/submit_state.dart';

class SignInCubit extends Cubit<SubmitState> {
  SignInCubit(this._signIn) : super(const SubmitIdle());

  final SignIn _signIn;

  Future<void> submit(SignInParams params) async {
    if (state is SubmitInProgress) return;
    emit(const SubmitInProgress());
    final result = await _signIn(params);
    // On success the router may already have closed the page.
    if (isClosed) return;
    emit(switch (result) {
      Ok() => const SubmitSuccess(),
      Err(:final failure) => SubmitFailure(failure),
    });
  }
}
