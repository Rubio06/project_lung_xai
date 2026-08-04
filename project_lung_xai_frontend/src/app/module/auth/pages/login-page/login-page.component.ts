import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { User } from '../../interfaces/auth.interface';
import { Router } from '@angular/router';

@Component({
    selector: 'app-login-page',
    imports: [ReactiveFormsModule],
    templateUrl: './login-page.component.html',
    styleUrl: './login-page.component.css',
})
export class LoginPageComponent {
    private fb = inject(FormBuilder);
    hasError = signal<boolean>(false);
    private authService = inject(AuthService);
    router = inject(Router);


    loginForm = this.fb.group({
        username: ['', [Validators.required]],
        password: ['', [Validators.required]],
    });


    public onSubmit() {
        if (this.loginForm.invalid) {
            this.hasError.set(true);

            setTimeout(() => {
                this.hasError.set(false);
            }, 1000);
            return;
        }

        const user: User = {
            username: this.loginForm.value.username!,
            password: this.loginForm.value.password!,
        };

        this.authService.login(user).subscribe({
            next: (isAuthenticated) => {
                if (isAuthenticated) {
                    this.router.navigateByUrl('/system');
                    return;
                }
                this.hasError.set(true);
                setTimeout(() => {
                    this.hasError.set(false);
                }, 1000);
            },
            error: (err) => {
                console.error('Login failed', err);
                this.hasError.set(true);

                setTimeout(() => {
                    this.hasError.set(false);
                }, 1000);
            },
        });

    }

}
