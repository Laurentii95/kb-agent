import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { ProfilePreferencesComponent } from '../profile-preferences/profile-preferences.component';
import { ProfileTwoFactorComponent } from '../profile-two-factor/profile-two-factor.component';

/**
 * The profile of the signed-in user: their preferences and their two-factor authentication.
 */
@Component({
  selector: 'kb-profile',
  imports: [
    PageHeaderComponent,
    ProfilePreferencesComponent,
    ProfileTwoFactorComponent,
    TranslatePipe,
  ],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss',
})
export class ProfileComponent {}
