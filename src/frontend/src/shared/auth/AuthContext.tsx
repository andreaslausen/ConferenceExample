import {
  useState,
  useCallback,
  type ReactNode,
} from "react";
import apiClient, { getToken, setToken, clearToken } from "../api/client";
import { AuthContext, RegistrationError, type AuthUser, type UserRole } from "./useAuth";

function decodeJwt(token: string): AuthUser {
  const payload = JSON.parse(atob(token.split(".")[1])) as Record<
    string,
    string
  >;
  return {
    id: payload["sub"],
    email: payload["email"],
    role: payload[
      "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
    ] as UserRole ?? payload["role"] as UserRole,
  };
}

function restoreUser(): { token: string; user: AuthUser } | null {
  const token = getToken();
  if (!token) return null;
  try {
    return { token, user: decodeJwt(token) };
  } catch {
    clearToken();
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const restored = restoreUser();
  const [token, setTokenState] = useState<string | null>(
    restored?.token ?? null,
  );
  const [user, setUser] = useState<AuthUser | null>(restored?.user ?? null);

  const login = useCallback(async (email: string, password: string) => {
    const { data, error } = await apiClient.POST("/api/Auth/login", {
      body: { email, password },
    });
    if (error || !data) {
      throw new Error("Ungültige Anmeldedaten");
    }
    const jwt = data.token;
    setToken(jwt);
    setTokenState(jwt);
    setUser(decodeJwt(jwt));
  }, []);

  const logout = useCallback(() => {
    clearToken();
    setTokenState(null);
    setUser(null);
  }, []);

  const register = useCallback(
    async (email: string, password: string, role: number, invitationCode?: string) => {
      const { data, error, response } = await apiClient.POST("/api/Auth/register", {
        body: { email, password, role, invitationCode: invitationCode?.trim() || null },
      });
      if (error || !data) {
        if (response.status === 403) {
          // The backend's messages are English; "no code configured" is the only 403 that is not
          // about the code the visitor typed.
          const disabled = (error as { message?: string } | undefined)?.message?.includes(
            "configured",
          );
          throw new RegistrationError(disabled ? "organizer-disabled" : "invitation-code");
        }
        throw new RegistrationError("other");
      }
      const jwt = data.token;
      setToken(jwt);
      setTokenState(jwt);
      setUser(decodeJwt(jwt));
    },
    [],
  );

  return (
    <AuthContext.Provider value={{ user, token, login, logout, register }}>
      {children}
    </AuthContext.Provider>
  );
}
