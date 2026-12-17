import { createContext, useContext } from "react";

export type UserRole = "Speaker" | "Organizer" | "Attendee";

export interface AuthUser {
  id: string;
  email: string;
  role: UserRole;
}

/** Why a registration was refused, when the backend names a reason the visitor can act on. */
export type RegistrationFailure = "invitation-code" | "organizer-disabled" | "other";

export class RegistrationError extends Error {
  readonly failure: RegistrationFailure;

  /** @param message What to tell the visitor, in German. */
  constructor(failure: RegistrationFailure, message: string) {
    super(message);
    this.failure = failure;
  }
}

export interface AuthContextValue {
  user: AuthUser | null;
  token: string | null;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
  register: (
    email: string,
    password: string,
    role: number,
    invitationCode?: string,
  ) => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
