import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LoginComponent } from './features/auth/components/login/login';
import { RegisterComponent } from './features/auth/components/register/register';
import { TaskListComponent } from './features/tasks/components/task-list/task-list';
import { LandingComponent } from './shared/components/landing/landing';
import { AuthGuard } from './core/guards/auth-guard';
import { AnonymousGuard } from './core/guards/anonymous-guard';

const routes: Routes = [
  { 
    path: '', 
    component: LandingComponent,
    canActivate: [AnonymousGuard]
  },
  { 
    path: 'auth/login', 
    component: LoginComponent,
    canActivate: [AnonymousGuard]
  },
  { 
    path: 'auth/register', 
    component: RegisterComponent,
    canActivate: [AnonymousGuard]
  },
  // Legacy routes for backward compatibility
  { path: 'login', redirectTo: '/auth/login' },
  { path: 'register', redirectTo: '/auth/register' },
  { 
    path: 'tasks', 
    component: TaskListComponent, 
    canActivate: [AuthGuard] 
  },
  { path: '**', redirectTo: '/' }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
