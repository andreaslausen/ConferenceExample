import { Navigate, useLocation } from "react-router-dom";
import { returnPathOf, withReturnPath } from "../lib/returnPath";
import { useAuth } from "../auth/useAuth";
import type { ReactNode } from "react";

interface Props {
  children: ReactNode;
}

export function ProtectedRoute({ children }: Props) {
  const { token } = useAuth();
  const location = useLocation();

  if (!token) {
    return <Navigate to={withReturnPath("/login", returnPathOf(location))} replace />;
  }

  return <>{children}</>;
}
