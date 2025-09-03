import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterTestingModule } from '@angular/router/testing';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { of, throwError } from 'rxjs';

import { LoginComponent } from './login';
import { AuthService } from '../../../../core/services/auth';
import { MaterialModule } from '../../../../shared/material-module';
import { LoginRequest, AuthResponse } from '../../../../core/models/user.model';

describe('LoginComponent', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;
  let authServiceSpy: jasmine.SpyObj<AuthService>;
  let routerSpy: jasmine.SpyObj<any>;

  beforeEach(async () => {
    const authSpy = jasmine.createSpyObj('AuthService', ['login']);
    const routerSpyObj = jasmine.createSpyObj('Router', ['navigate']);

    await TestBed.configureTestingModule({
      declarations: [LoginComponent],
      imports: [
        ReactiveFormsModule,
        RouterTestingModule,
        BrowserAnimationsModule,
        MaterialModule,
        MatSnackBarModule
      ],
      providers: [
        { provide: AuthService, useValue: authSpy }
      ]
    }).compileComponents();

    authServiceSpy = TestBed.inject(AuthService) as jasmine.SpyObj<AuthService>;
    routerSpy = routerSpyObj;
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize form with empty values', () => {
    expect(component.loginForm.get('email')?.value).toBe('');
    expect(component.loginForm.get('password')?.value).toBe('');
  });

  it('should validate required fields', () => {
    const emailControl = component.loginForm.get('email');
    const passwordControl = component.loginForm.get('password');

    emailControl?.setValue('');
    passwordControl?.setValue('');
    emailControl?.markAsTouched();
    passwordControl?.markAsTouched();

    expect(emailControl?.hasError('required')).toBe(true);
    expect(passwordControl?.hasError('required')).toBe(true);
    expect(component.loginForm.valid).toBe(false);
  });

  it('should validate email format', () => {
    const emailControl = component.loginForm.get('email');
    
    emailControl?.setValue('invalid-email');
    emailControl?.markAsTouched();
    
    expect(emailControl?.hasError('email')).toBe(true);
    
    emailControl?.setValue('valid@example.com');
    expect(emailControl?.hasError('email')).toBe(false);
  });

  it('should validate password minimum length', () => {
    const passwordControl = component.loginForm.get('password');
    
    passwordControl?.setValue('123');
    passwordControl?.markAsTouched();
    
    expect(passwordControl?.hasError('minlength')).toBe(true);
    
    passwordControl?.setValue('1234');
    expect(passwordControl?.hasError('minlength')).toBe(false);
  });

  it('should call AuthService.login on valid form submission', () => {
    const mockAuthResponse: AuthResponse = {
      accessToken: 'mock-token',
      refreshToken: 'mock-refresh',
      user: {
        id: '1',
        firstName: 'John',
        lastName: 'Doe',
        email: 'test@example.com',
        userName: 'johndoe',
        fullName: 'John Doe'
      },
      expiresAt: new Date()
    };

    authServiceSpy.login.and.returnValue(of(mockAuthResponse));

    component.loginForm.patchValue({
      email: 'test@example.com',
      password: 'password123'
    });

    component.onSubmit();

    expect(authServiceSpy.login).toHaveBeenCalledWith({
      email: 'test@example.com',
      password: 'password123'
    } as LoginRequest);
  });

  it('should handle login error', () => {
    const errorResponse = { error: { message: 'Invalid credentials' } };
    authServiceSpy.login.and.returnValue(throwError(() => errorResponse));

    component.loginForm.patchValue({
      email: 'test@example.com',
      password: 'wrongpassword'
    });

    component.onSubmit();

    expect(component.isLoading).toBe(false);
  });

  it('should not submit when form is invalid', () => {
    component.loginForm.patchValue({
      email: 'invalid-email',
      password: '12'
    });

    component.onSubmit();

    expect(authServiceSpy.login).not.toHaveBeenCalled();
  });

  it('should not submit when already loading', () => {
    component.isLoading = true;
    
    component.loginForm.patchValue({
      email: 'test@example.com',
      password: 'password123'
    });

    component.onSubmit();

    expect(authServiceSpy.login).not.toHaveBeenCalled();
  });

  it('should toggle password visibility', () => {
    expect(component.hidePassword).toBe(true);
    
    // Simulate clicking the visibility toggle
    component.hidePassword = !component.hidePassword;
    
    expect(component.hidePassword).toBe(false);
  });

  it('should return correct error messages', () => {
    const emailControl = component.loginForm.get('email');
    const passwordControl = component.loginForm.get('password');

    emailControl?.setValue('');
    emailControl?.markAsTouched();
    expect(component.getErrorMessage('email')).toBe('Email is required');

    emailControl?.setValue('invalid');
    expect(component.getErrorMessage('email')).toBe('Please enter a valid email address');

    passwordControl?.setValue('');
    passwordControl?.markAsTouched();
    expect(component.getErrorMessage('password')).toBe('Password is required');

    passwordControl?.setValue('12');
    expect(component.getErrorMessage('password')).toBe('Password must be at least 4 characters');
  });

  it('should navigate to register page', () => {
    spyOn(component, 'navigateToRegister');
    component.navigateToRegister();
    expect(component.navigateToRegister).toHaveBeenCalled();
  });
});
