import { createContext, useContext } from "react";

export type UserRole = "Speaker" | "Organizer" | "Attendee";

export interface AuthUser {
  id: string;
  email: string;
  role: UserRole;
}

/** Why a registration was refused, in German and meant to be shown to the visitor. */
export class RegistrationError extends Error {}

export interface AuthContextValue {
  user: AuthUser | null;
  token: string | null;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
  register: (
    email: string,
    password: string,
    role: number,
  ) => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
