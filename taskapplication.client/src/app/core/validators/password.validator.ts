import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export class PasswordValidator {
  static passwordStrength(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const value = control.value;
      
      if (!value) {
        return null;
      }

      const hasNumber = /[0-9]/.test(value);
      const hasUpper = /[A-Z]/.test(value);
      const hasLower = /[a-z]/.test(value);
      const hasSpecial = /[#?!@$%^&*-]/.test(value);
      const hasMinLength = value.length >= 8;

      const passwordValid = hasNumber && hasUpper && hasLower && hasSpecial && hasMinLength;

      if (!passwordValid) {
        return {
          passwordStrength: {
            hasNumber,
            hasUpper,
            hasLower,
            hasSpecial,
            hasMinLength
          }
        };
      }

      return null;
    };
  }

  static matchPasswords(passwordKey: string, confirmPasswordKey: string): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
      const password = group.get(passwordKey);
      const confirmPassword = group.get(confirmPasswordKey);

      if (!password || !confirmPassword) {
        return null;
      }

      if (password.value !== confirmPassword.value) {
        confirmPassword.setErrors({ passwordMismatch: true });
        return { passwordMismatch: true };
      } else {
        const errors = confirmPassword.errors;
        if (errors && errors['passwordMismatch']) {
          delete errors['passwordMismatch'];
          confirmPassword.setErrors(Object.keys(errors).length === 0 ? null : errors);
        }
        return null;
      }
    };
  }

  static getPasswordStrengthScore(password: string): number {
    if (!password) return 0;
    
    let score = 0;
    
    if (password.length >= 8) score++;
    if (/[a-z]/.test(password)) score++;
    if (/[A-Z]/.test(password)) score++;
    if (/[0-9]/.test(password)) score++;
    if (/[#?!@$%^&*-]/.test(password)) score++;
    
    return score;
  }

  static getPasswordStrengthText(score: number): string {
    switch (score) {
      case 0:
      case 1: return 'Very Weak';
      case 2: return 'Weak';
      case 3: return 'Fair';
      case 4: return 'Good';
      case 5: return 'Strong';
      default: return 'Very Weak';
    }
  }

  static getPasswordStrengthColor(score: number): string {
    switch (score) {
      case 0:
      case 1: return '#f44336'; // red
      case 2: return '#ff9800'; // orange
      case 3: return '#ffeb3b'; // yellow
      case 4: return '#8bc34a'; // light green
      case 5: return '#4caf50'; // green
      default: return '#f44336';
    }
  }
}
