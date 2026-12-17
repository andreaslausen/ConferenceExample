/** The company and links a speaker stated in their profile; renders nothing when there are none. */
export function SpeakerCompanyAndLinks({
  company,
  links,
}: {
  company?: string | null;
  links?: string[] | null;
}) {
  const shown = links ?? [];
  if (!company && shown.length === 0) return null;

  return (
    <div className="mt-0.5 text-sm">
      {company && <p className="text-muted-foreground">{company}</p>}
      {shown.length > 0 && (
        <ul className="mt-0.5 space-y-0.5">
          {shown.map((link) => (
            <li key={link} className="truncate">
              <a
                href={link}
                target="_blank"
                rel="noopener noreferrer"
                className="text-primary underline"
              >
                {link}
              </a>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
