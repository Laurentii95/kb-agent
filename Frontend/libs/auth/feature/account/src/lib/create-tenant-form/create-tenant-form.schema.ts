import * as z from 'zod';
import { WORKSPACE_NAME_FIELD } from '../workspace-name.schema';

export const CREATE_TENANT_FORM = z.object({
  name: WORKSPACE_NAME_FIELD,
});

export type CreateTenantForm = z.infer<typeof CREATE_TENANT_FORM>;
