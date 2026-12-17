import { Link, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../shared/auth/useAuth";
import { safeReturnPath, withReturnPath } from "../shared/lib/returnPath";

const HOME_BY_ROLE = {
  Speaker: { to: "/my-talks", label: "Zu Meine Talks" },
  Organizer: { to: "/organizer/conferences", label: "Zur Verwaltung" },
  Attendee: { to: "/", label: "Zur Startseite" },
} as const;

export default function ForbiddenPage() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const wanted = safeReturnPath((location.state as { from?: string | null } | null)?.from);
  const home = user ? HOME_BY_ROLE[user.role] : null;

  function switchAccount() {
    logout();
    navigate(withReturnPath("/login", wanted), { replace: true });
  }

  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-4 p-8 text-center">
      <h1 className="text-4xl font-bold">Kein Zugriff</h1>
      <p className="text-muted-foreground">
        Du hast keine Berechtigung für diese Seite.
      </p>
      <div className="flex flex-wrap items-center justify-center gap-x-6 gap-y-2">
        {home && (
          <Link to={home.to} className="text-primary underline">
            {home.label}
          </Link>
        )}
        {user && (
          <button type="button" onClick={switchAccount} className="text-primary underline">
            Mit anderem Konto anmelden
          </button>
        )}
        {(!home || home.to !== "/") && (
          <Link to="/" className="text-primary underline">
            Zur Startseite
          </Link>
        )}
      </div>
    </div>
  );
}
