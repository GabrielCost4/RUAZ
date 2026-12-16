import { TypeActivity } from '../../../shared/enums/type-activity.enum';

export interface RegisterRequest {
  name: string;
  email: string;
  password: string;
  typeActivity: TypeActivity;
}
