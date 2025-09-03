import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth';
import { ApiTestService } from '../../../core/services/api-test.service';
import { MatSnackBar } from '@angular/material/snack-bar';

@Component({
  selector: 'app-landing',
  standalone: false,
  templateUrl: './landing.html',
  styleUrl: './landing.css'
})
export class LandingComponent implements OnInit {

  constructor(
    private router: Router,
    private authService: AuthService,
    private apiTestService: ApiTestService,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    // If user is already authenticated, redirect to tasks
    if (this.authService.isAuthenticated()) {
      this.router.navigate(['/tasks']);
    }
  }

  navigateToLogin(): void {
    this.router.navigate(['/auth/login']);
  }

  navigateToRegister(): void {
    this.router.navigate(['/auth/register']);
  }

  scrollToFeatures(): void {
    const featuresSection = document.querySelector('.features-section');
    if (featuresSection) {
      featuresSection.scrollIntoView({ 
        behavior: 'smooth',
        block: 'start'
      });
    }
  }

  // Test API connection and CORS
  testApiConnection(): void {
    this.apiTestService.testConnection().subscribe({
      next: (response) => {
        this.snackBar.open('✅ API Connection Successful!', 'Close', { 
          duration: 3000,
          panelClass: ['success-snackbar']
        });
        console.log('API Response:', response);
      },
      error: (error) => {
        this.snackBar.open('❌ API Connection Failed - Check CORS configuration', 'Close', { 
          duration: 5000,
          panelClass: ['error-snackbar']
        });
        console.error('API Error:', error);
      }
    });
  }
}