using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

sealed class DeviceFlows
{
    static string Token(int bytes) => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(bytes));
    static byte[] Hash(string value) => SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(value));
    readonly Dictionary<string, Flow> flows = new(StringComparer.Ordinal);
    readonly object gate = new();

    sealed class Flow(byte[] proof, string pin)
    {
        public readonly byte[] Proof = proof;
        public readonly DateTimeOffset Expires = DateTimeOffset.UtcNow.AddMinutes(10);
        public string? Alias;
        public int Attempts, PinAttempts;
        public readonly string Pin = pin;
    }

    public (string Id, string Proof, string Pin)? Start()
    {
        lock (gate)
        {
            foreach (string id in flows.Where(p => p.Value.Expires <= DateTimeOffset.UtcNow).Select(p => p.Key).ToArray())
                flows.Remove(id);
            if (flows.Count >= 2000) return null;
            string idNew = Token(24), proof = Token(32);
            string pin = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
            flows.Add(idNew, new Flow(Hash(proof), pin));
            return (idNew, proof, pin);
        }
    }

    Flow? Find(string id) => flows.TryGetValue(id, out var flow) && flow.Expires > DateTimeOffset.UtcNow ? flow : null;

    public bool Active(string id)
    {
        lock (gate) return Find(id) is { Alias: null, Attempts: < 5, PinAttempts: < 5 };
    }

    public bool MatchPin(string id, string pin)
    {
        lock (gate)
        {
            if (Find(id) is not { Alias: null, Attempts: < 5, PinAttempts: < 5 } flow) return false;
            if (pin == flow.Pin) return true;
            flow.PinAttempts++;
            return false;
        }
    }

    public bool TrySecondFactor(string id)
    {
        lock (gate)
        {
            if (Find(id) is not { Alias: null, Attempts: < 5 } flow) return false;
            flow.Attempts++;
            return true;
        }
    }

    public bool Complete(string id, string alias)
    {
        lock (gate)
        {
            if (Find(id) is not { Alias: null } flow) return false;
            flow.Alias = alias;
            return true;
        }
    }

    public (bool Found, string? Alias) Poll(string id, string proof)
    {
        if (proof.Length != 43) return (false, null);
        lock (gate)
        {
            if (Find(id) is not { } flow || !CryptographicOperations.FixedTimeEquals(Hash(proof), flow.Proof))
                return (false, null);
            if (flow.Alias != null) flows.Remove(id);
            if (flow.Alias == null && flow.Attempts >= 5) return (false, null);
            return (true, flow.Alias);
        }
    }
}
