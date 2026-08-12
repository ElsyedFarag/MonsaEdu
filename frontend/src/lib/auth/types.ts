export type Role = "SuperAdmin" | "Admin" | "Teacher" | "Student" | "Parent";

export interface AuthUser {
  userId: number;
  fullName: string;
  roles: Role[];
}

export interface LoginPayload {
  identifier: string; // بريد إلكتروني أو رقم هاتف
  password: string;
}

export type SocialProvider = "Google" | "Facebook";

export interface SocialLoginPayload {
  provider: SocialProvider;
  token: string;
  gradeId?: number;
  governorateId?: number;
  centerId?: number;
}

export interface SocialLoginResult {
  needsProfileCompletion: boolean;
  suggestedFullName: string | null;
  userId: number | null;
  fullName: string | null;
  accessToken: string | null;
  roles: Role[] | null;
}

export interface LoginResult {
  userId: number;
  fullName: string;
  accessToken: string | null;
  roles: Role[];
  requiresTwoFactor: boolean;
}

export interface TwoFactorStatus {
  isEnabled: boolean;
  isMandatory: boolean;
}

export interface RegisterStudentPayload {
  fullName: string;
  email?: string;
  phone?: string;
  password: string;
  governorateId?: number;
  centerId?: number;
  gradeId: number;
  referralCode?: string;
}

export interface RegisterTeacherPayload {
  fullName: string;
  email?: string;
  phone?: string;
  password: string;
  bio?: string;
  governorateId?: number;
  centerId?: number;
}

export interface RegisterParentPayload {
  fullName: string;
  email?: string;
  phone?: string;
  password: string;
}

export interface RegisterResult {
  userId: number;
  accessToken: string;
  referralApplied: boolean;
}
