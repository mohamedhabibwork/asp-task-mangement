import { HttpClientModule, HTTP_INTERCEPTORS } from '@angular/common/http';
import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { ReactiveFormsModule } from '@angular/forms';

import { AppRoutingModule } from './app-routing-module';
import { App } from './app';

// Material Module
import { MaterialModule } from './shared/material-module';

// Components
import { LoginComponent } from './features/auth/components/login/login';
import { RegisterComponent } from './features/auth/components/register/register';
import { TaskListComponent } from './features/tasks/components/task-list/task-list';
import { TaskFormComponent } from './features/tasks/components/task-form/task-form';
import { HeaderComponent } from './shared/components/header/header';
import { LandingComponent } from './shared/components/landing/landing';

// Services and Guards
import { AuthInterceptor } from './core/interceptors/auth-interceptor';
import { CorsTestService } from './core/services/cors-test.service';

@NgModule({
  declarations: [
    App,
    LoginComponent,
    RegisterComponent,
    TaskListComponent,
    TaskFormComponent,
    HeaderComponent,
    LandingComponent
  ],
  imports: [
    BrowserModule,
    BrowserAnimationsModule,
    HttpClientModule,
    ReactiveFormsModule,
    AppRoutingModule,
    MaterialModule
  ],
  providers: [
    {
      provide: HTTP_INTERCEPTORS,
      useClass: AuthInterceptor,
      multi: true
    },
    CorsTestService
  ],
  bootstrap: [App]
})
export class AppModule { }
